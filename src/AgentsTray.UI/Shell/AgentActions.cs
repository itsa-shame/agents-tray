using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Config;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Core.Settings;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.UI.Card;
using AgentsTray.UI.Platform;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Shell;

/// <summary>Where actions show their questions and errors: the card, opened first if needed.</summary>
public interface ICardHost
{
    Window? CardWindow { get; }

    /// <summary>The window a folder picker belongs to: the settings window while it is open, else the card.</summary>
    Window? PickerOwner { get; }

    /// <summary>Opens the card (if hidden) and returns its page for an alert.</summary>
    Page ShowCardForDialog();

    /// <summary>The page an alert goes to: the settings window's while it is the active one, else the card's (opened).</summary>
    Page DialogPage();

    /// <summary>While a dialog or picker is open, losing focus must not hide the card.</summary>
    IDisposable HoldOpen();
}

/// <summary>What the card and the tray menu can do. Failures are logged and told to the user.</summary>
public sealed partial class AgentActions(AppState state, IPlatformShell shell, ICardHost host, ILoggerFactory loggers)
    : ICardActions
{
    private Texts T => state.Texts;

    /// <summary>The installed agents, from the card's last snapshot; until the first one, every agent.</summary>
    public Func<IReadOnlyList<AgentKind>> InstalledAgents { get; init; } = () => AgentKinds.All;

    private readonly ProcessLauncher _launcher = new(shell.Os, loggers.CreateLogger<ProcessLauncher>());
    private readonly ILogger<AgentActions> _logger = loggers.CreateLogger<AgentActions>();

    /// <summary>"New agent" with a tile selected: its agent, on that subscription for Claude.</summary>
    public void NewAgent(AccountRow tile, string? folder)
    {
        Launch(tile.NewAgentRequest(folder ?? state.Config.DefaultFolder));
    }

    /// <summary>
    ///     OK / Apply in the settings: saves every drafted change at once (the controller then
    ///     registers changed shortcuts), then makes a drafted Claude subscription the default one.
    /// </summary>
    public void ApplySettings(SettingsDraft draft)
    {
        var updated = draft.ApplyTo(state.Config);
        if (updated != state.Config)
            try
            {
                state.UpdateConfig(updated);
                _logger.LogInformation("config: settings applied");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(error, "config: could not save the settings");
                _ = InfoAsync(T.ActionError, error.Message);
                return;
            }

        if (draft.Default is { } choice && AgentKinds.HasSubscriptions(choice.Agent) &&
            state.Accounts.DefaultFor(choice.Agent).Id != choice.Id)
            _ = ApplyAsync(AccountOps.SetDefault(state.Accounts, choice.Id));
    }

    public Task<KeyChord?> RecordHotkeyAsync()
    {
        return shell.RecordHotkeyAsync();
    }

    public void CancelHotkeyRecording()
    {
        shell.CancelHotkeyRecording();
    }

    /// <summary>
    ///     Signs the main Codex or Antigravity subscription in, in a terminal in the default folder: <c>codex login</c>, or
    ///     <c>agy</c>, which asks to sign in on start. The tile appears once the card sees the login.
    /// </summary>
    public void SignIn(AgentKind agent)
    {
        Launch(new LaunchRequest(state.Config.DefaultFolder, AccountsState.MainIdOf(agent), null, agent, true));
    }

    /// <summary>
    ///     A Claude session resumes on the default subscription; a Codex or Antigravity one in the folder of the
    ///     subscription that holds it.
    /// </summary>
    public void Resume(RecentRow row)
    {
        Launch(new LaunchRequest(row.Cwd,
            AgentKinds.HasFolders(row.Agent)
                ? row.AccountId ?? AccountsState.MainIdOf(row.Agent)
                : state.Accounts.Default.Id,
            row.SessionId, row.Agent));
    }

    public async Task FocusAsync(SessionRow row)
    {
        bool focused;
        try
        {
            focused = await Task.Run(() => shell.FocusSession(row.Pid));
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or IOException
                                          or COMException)
        {
            _logger.LogError(error, "focus: pid {Pid}", row.Pid);
            focused = false;
        }

        _logger.LogInformation("focus: pid {Pid} {Result}", row.Pid, focused ? "brought forward" : "not found");
        if (!focused) await InfoAsync(T.WindowNotFound, row.Title);
    }

    public void OpenFolder(string? folder)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            _ = InfoAsync(T.ActionError, folder ?? "");
            return;
        }

        Start(FolderCommand.For(shell.Os, folder), T.ActionError);
    }

    public async Task StopAsync(SessionRow row)
    {
        if (!await ConfirmAsync(T.StopTitle, string.Format(T.StopText, row.Title), T.StopSession)) return;

        if (!ProcessProbes.For(shell.Os).IsAlive(row.Pid, row.ProcStart, row.StartedAt)) return;

        // The whole tree from one snapshot, before anything ends (ProcessTree; W4), on a background thread.
        var order = await Task.Run(() => ProcessTree.KillOrder(row.Pid, ProcessSnapshot(), Environment.ProcessId));
        try
        {
            using var process = Process.GetProcessById(row.Pid);
            process.Kill();
        }
        catch (ArgumentException)
        {
            // It ended on its own meanwhile.
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            _logger.LogError(error, "stop: pid {Pid}", row.Pid);
            await InfoAsync(T.ActionError, error.Message);
            return;
        }

        var ended = order.Skip(1).Count(EndProcess);
        _logger.LogInformation("stop: terminated pid {Pid} ({SessionId}) and {Ended} of {Started} processes it started",
            row.Pid, row.SessionId ?? "?", ended, order.Count - 1);
    }

    public void OpenSetupToken()
    {
        var claude = LaunchChoice.Executable(AgentKind.Claude, state.Config.Versions.For(AgentKind.Claude),
                         _ => ClaudeLocator.FindDefault())
                     ?? (shell.Os == HostOs.MacOS ? MacTerminalCommands.BareClaude : null);
        if (claude is null)
        {
            _ = InfoAsync(T.ClaudeNotFound);
            return;
        }

        try
        {
            Start(Terminals().ForSetupToken(claude, Host.HomeDirectory()), T.LaunchError);
        }
        catch (ArgumentException error)
        {
            _logger.LogError(error, "setup-token: bad command");
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    /// <summary>Renames a subscription (the settings); the error text, or null when it was renamed and saved.</summary>
    public string? RenameAccount(string id, string name)
    {
        var result = AccountOps.Rename(state.Accounts, id, name);
        if (!result.IsOk) return T.ErrorText(result.Error!.Value);

        try
        {
            state.UpdateAccounts(result.Value!);
            _logger.LogInformation("accounts: renamed a subscription");
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not save");
            return $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>
    ///     Removes a subscription after asking; for a Codex or Antigravity one the answer also says whether its folder
    ///     goes too.
    /// </summary>
    public async Task RemoveAccountAsync(AccountRow row)
    {
        if (AgentKinds.HasFolders(row.Agent))
        {
            await RemoveFolderAccountAsync(row);
            return;
        }

        if (await ConfirmAsync(T.RemoveTitle, string.Format(T.RemoveText, row.Name), T.RemoveAccount))
            await ApplyAsync(AccountOps.Remove(state.Accounts, row.Id));
    }

    /// <summary>What the agent's main folder has to copy into a new subscription's folder (Codex, Antigravity).</summary>
    public IReadOnlyList<SeedItem> SeedChoices(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => CodexHomeSeed.Available(CodexPaths.Default()),
            AgentKind.Antigravity => AgyHomeSeed.Available(AntigravityPaths.Default()),
            _ => []
        };
    }

    /// <summary>
    ///     Adds a Codex or Antigravity subscription: creates its folder with the chosen items copied from the main one (for
    ///     Antigravity also the status line), saves it, then opens its sign-in there (<c>codex login</c>; <c>agy</c>, which
    ///     asks on start). Returns the error text, or null when it was added.
    /// </summary>
    public async Task<string?> AddFolderAccountAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items)
    {
        var result = AccountOps.AddWithFolder(state.Accounts, agent, name, DateTimeOffset.UtcNow);
        if (!result.IsOk) return T.ErrorText(result.Error!.Value);

        var account = result.Value!.Accounts[^1];
        var home = state.Paths.FolderFor(agent, account.Id);
        try
        {
            await Task.Run(() => SeedFolder(agent, home, items));
            state.UpdateAccounts(result.Value);
            _logger.LogInformation("accounts: added a subscription ({Agent}, {ItemCount} items to copy)",
                AgentKinds.Code(agent), items.Count);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not set up the {Agent} folder", AgentKinds.Code(agent));
            return $"{T.ActionError}: {error.Message}";
        }

        Launch(new LaunchRequest(state.Config.DefaultFolder, account.Id, null, agent, true));
        return null;
    }

    public async Task<string?> AddAccountAsync(string name, string token)
    {
        OpResult<AccountsState> result;
        try
        {
            // The key store may ask to be unlocked (Keychain, Secret Service): not on the UI thread.
            var accounts = state.Accounts;
            result = await Task.Run(() =>
                AccountOps.Add(accounts, name, token, TokenProtectors.ForCurrentHost(), DateTimeOffset.UtcNow));
        }
        catch (Exception error) when (error is TokenProtectionException or CryptographicException
                                          or PlatformNotSupportedException)
        {
            _logger.LogError(error, "accounts: could not protect the token");
            return $"{T.ActionError}: {error.Message}";
        }

        if (!result.IsOk) return T.ErrorText(result.Error!.Value);

        try
        {
            state.UpdateAccounts(result.Value!);
            _logger.LogInformation("accounts: added a subscription");
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not save");
            return $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>A tile's menu: hides the tile or sets its background (tile_looks).</summary>
    public void SetTileLook(string id, TileLook look)
    {
        if (state.Config.Tiles.For(id) == look) return;

        SaveTiles(state.Config.Tiles.With(id, look).Normalized(),
            look.Hidden ? "config: tile hidden" : "config: tile look changed");
    }

    /// <summary>A recent session's pin (pinned_sessions): to the top of Recent, or off it.</summary>
    public void TogglePinnedSession(RecentRow row)
    {
        var pins = state.Config.PinnedSessions;
        var updated = pins.Contains(row.SessionId)
            ? pins.Unpin(row.SessionId)
            : pins.Pin(row.ToSession().ToPinnedSession());
        SaveConfig(state.Config with { PinnedSessions = updated },
            updated.Contains(row.SessionId) ? "config: session pinned" : "config: session unpinned",
            "config: could not save the pinned sessions");
    }

    /// <summary>A history tab's menu (history_folders): pins, unpins or hides a project folder.</summary>
    public void SetHistoryFolders(HistoryFolders folders)
    {
        if (folders != state.Config.History)
            SaveConfig(state.Config with { History = folders }, "config: history folders changed",
                "config: could not save the history folders");
    }

    /// <summary>The view menu's "Show hidden tiles": every hidden tile back, backgrounds kept.</summary>
    public void ShowAllTiles()
    {
        SaveTiles(state.Config.Tiles.ShowingAll(), "config: hidden tiles shown");
    }

    /// <summary>The subscriptions as tiles, icons or a list (general_settings.subscription_view).</summary>
    public void SetSubscriptionView(TileMode view)
    {
        if (state.Config.SubscriptionView == view) return;

        try
        {
            state.UpdateConfig(state.Config with { SubscriptionView = view });
            _logger.LogInformation("config: subscription view = {View}", SubscriptionViews.Code(view));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the subscription view");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    public void OpenDataFolder()
    {
        Directory.CreateDirectory(state.Paths.DataDir);
        OpenFolder(state.Paths.DataDir);
    }

    public async Task<string?> PickFolderAsync()
    {
        using (host.HoldOpen())
        {
            return host.PickerOwner is { } window
                ? await shell.PickFolderAsync(window, state.Config.DefaultFolder)
                : null;
        }
    }

    /// <summary>The default agent (an installed one, <see cref="AgentKinds.LaunchDefault" />) on its default subscription.</summary>
    public void NewAgent(string? folder)
    {
        NewAgent(folder, AgentKinds.LaunchDefault(state.Config.DefaultAgent, InstalledAgents()));
    }

    /// <summary>The agent on its default subscription.</summary>
    public void NewAgent(string? folder, AgentKind agent)
    {
        Launch(new LaunchRequest(folder ?? state.Config.DefaultFolder, DefaultAccountId(agent), null, agent));
    }

    /// <summary>The tray menu's "Choose folder…": the default agent there.</summary>
    public async Task ChooseFolderAsync()
    {
        if (await PickFolderAsync() is { } folder) NewAgent(folder);
    }

    public async Task ChooseFolderAsync(AccountRow tile)
    {
        if (await PickFolderAsync() is { } folder) NewAgent(tile, folder);
    }

    /// <summary>
    ///     "Default folder": new agents always start in <paramref name="folder" /> (config defaultFolder); null = in the
    ///     last folder.
    /// </summary>
    public void PinFolder(string? folder)
    {
        if (state.Config.PinnedFolder == folder) return;

        try
        {
            state.UpdateConfig(state.Config with { PinnedFolder = folder });
            _logger.LogInformation("config: default folder = {Folder}", folder is null ? "last used" : "pinned");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the default folder");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>"Default folder" → "Choose folder…": pins the picked folder.</summary>
    public async Task ChoosePinnedFolderAsync()
    {
        if (await PickFolderAsync() is { } folder) PinFolder(folder);
    }

    /// <summary>Saves a global shortcut (null clears it); the controller registers the new set.</summary>
    public void SetHotkey(HotkeyAction action, Hotkey? hotkey)
    {
        if (state.Config.Hotkeys.For(action) == hotkey) return;

        try
        {
            state.UpdateConfig(state.Config with { Hotkeys = state.Config.Hotkeys.With(action, hotkey) });
            _logger.LogInformation("config: shortcut for {Action} {Change}", Hotkeys.Code(action),
                hotkey is null ? "cleared" : "set");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the shortcut");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>Every process with its parent and start, for <see cref="ProcessTree" />.</summary>
    private IReadOnlyList<ProcessNode> ProcessSnapshot()
    {
        var inspector = ProcessInspectors.For(shell.Os);
        var nodes = new List<ProcessNode>();
        foreach (var process in Process.GetProcesses())
            using (process)
            {
                nodes.Add(new ProcessNode(process.Id, inspector.ParentId(process.Id), StartOf(process)));
            }

        return nodes;
    }

    private static DateTime? StartOf(Process process)
    {
        try
        {
            return process.StartTime.ToUniversalTime();
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Ends one process of a stopped session's tree; false when it was gone already or could not be ended.</summary>
    private bool EndProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            _logger.LogError(error, "stop: pid {Pid} (started by the session)", pid);
            return false;
        }
    }

    /// <summary>
    ///     "Default agent" in the settings: its agent becomes the default agent, and a subscription that agent's default
    ///     one.
    /// </summary>
    public void UseAccount(AccountRow row)
    {
        SelectAgent(row.Agent);
        if (AgentKinds.HasSubscriptions(row.Agent) && state.Accounts.DefaultFor(row.Agent).Id != row.Id)
            _ = ApplyAsync(AccountOps.SetDefault(state.Accounts, row.Id));
    }

    public void SetLanguage(Language language)
    {
        try
        {
            state.UpdateConfig(state.Config with { Language = language });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the language");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    private void SaveConfig(AppConfig config, string done, string failed)
    {
        try
        {
            state.UpdateConfig(config);
            _logger.LogInformation("{Text}", done);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "{Text}", failed);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    private void SaveTiles(TileLooks tiles, string message)
    {
        if (tiles == state.Config.Tiles) return;

        try
        {
            state.UpdateConfig(state.Config with { Tiles = tiles });
            _logger.LogInformation("{Text}", message);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the tiles");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one.</summary>
    public void SetTerminal(TerminalTarget terminal)
    {
        if (state.Config.Terminal == terminal) return;

        try
        {
            state.UpdateConfig(state.Config with { Terminal = terminal });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the terminal");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    public async Task InfoAsync(string title, string message = "")
    {
        using (host.HoldOpen())
        {
            await host.DialogPage().DisplayAlertAsync(title, message, "OK");
        }
    }

    /// <summary>The subscription a request for the agent carries: its default one.</summary>
    private string DefaultAccountId(AgentKind agent)
    {
        return AgentKinds.HasSubscriptions(agent) ? state.Accounts.DefaultFor(agent).Id : state.Accounts.Default.Id;
    }

    /// <summary>A folder left from a removed subscription keeps its own items; a new one that fails to fill is removed again.</summary>
    private void SeedFolder(AgentKind agent, string home, IReadOnlyCollection<SeedItem> items)
    {
        var existed = Directory.Exists(home);
        try
        {
            if (agent == AgentKind.Antigravity)
                AgyHomeSeed.Create(AntigravityPaths.Default(), home, items,
                    AgySettingsEditor.CommandFor(shell.Os, shell.CliPath));
            else
                CodexHomeSeed.Create(CodexPaths.Default(), home, items);
        }
        catch (Exception error) when (!existed && error is IOException or UnauthorizedAccessException)
        {
            try
            {
                Directory.Delete(home, true);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // The half-filled folder stays; adding the same name again keeps what it has.
            }

            throw;
        }
    }

    /// <summary>
    ///     Remove and keep the folder, remove and delete it, or cancel; a folder that cannot go is reported, the
    ///     subscription is gone either way.
    /// </summary>
    private async Task RemoveFolderAccountAsync(AccountRow row)
    {
        string? choice;
        var keep = string.Format(T.FolderKeep, AgentKinds.DisplayName(row.Agent));
        using (host.HoldOpen())
        {
            choice = await host.DialogPage().DisplayActionSheetAsync(string.Format(T.FolderRemoveTitle, row.Name),
                T.Cancel, T.FolderDelete, keep);
        }

        var deleteFolder = choice == T.FolderDelete;
        if (!deleteFolder && choice != keep) return;

        await ApplyAsync(AccountOps.Remove(state.Accounts, row.Id));
        if (!deleteFolder || state.Accounts.Find(row.Id) is not null) return;

        try
        {
            await Task.Run(() =>
                FolderSeed.Delete(state.Paths.HomesDirOf(row.Agent), state.Paths.FolderFor(row.Agent, row.Id)));
            _logger.LogInformation("accounts: deleted the {Agent} folder of a removed subscription",
                AgentKinds.Code(row.Agent));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _logger.LogError(error, "accounts: could not delete the subscription folder");
            await InfoAsync(T.ActionError, string.Format(T.FolderNotDeleted, error.Message));
        }
    }

    /// <summary>Makes <paramref name="agent" /> the one "New agent" starts (saved in the settings).</summary>
    private void SelectAgent(AgentKind agent)
    {
        if (state.Config.DefaultAgent == agent) return;

        try
        {
            state.UpdateConfig(state.Config with { DefaultAgent = agent });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the default agent");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    private async Task<bool> ConfirmAsync(string title, string message, string confirm)
    {
        using (host.HoldOpen())
        {
            return await host.DialogPage().DisplayAlertAsync(title, message, confirm, T.Cancel);
        }
    }

    private async Task ApplyAsync(OpResult<AccountsState> result)
    {
        if (!result.IsOk)
        {
            await InfoAsync(T.ErrorText(result.Error!.Value));
            return;
        }

        try
        {
            state.UpdateAccounts(result.Value!);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not save");
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    private void Launch(LaunchRequest request)
    {
        // New agents and resumes run with the agent's active launch configuration; sign-ins never do.
        request = request with
        {
            ConfigId = request.SignIn
                ? null
                : request.ConfigId ?? state.Config.LaunchConfigs.For(request.Agent).ForSubscription(request.AccountId)
                    ?.Id
        };
        if (!Directory.Exists(request.Folder))
        {
            _ = InfoAsync(T.LaunchError, request.Folder);
            return;
        }

        if (!File.Exists(shell.CliPath))
        {
            _logger.LogError("launch: missing {CliPath}", shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        // The CLI looks for the agent again inside the terminal (a macOS app gets a minimal PATH, so
        // a miss here is only final on Windows and Linux).
        if (request.Agent != AgentKind.Claude && shell.Os != HostOs.MacOS
                                              && LaunchChoice.Executable(request.Agent,
                                                  state.Config.Versions.For(request.Agent),
                                                  AgentLocator.FindDefault) is null)
        {
            _ = InfoAsync(string.Format(T.AgentNotFound, AgentKinds.DisplayName(request.Agent)),
                AgentLocator.CommandName(request.Agent));
            return;
        }

        try
        {
            if (Start(Terminals().ForAgent(request, shell.CliPath, state.Config.Terminal), T.LaunchError)
                && request.ResumeSessionId is null && !request.SignIn)
                RememberFolder(request.Folder);
        }
        catch (ArgumentException error)
        {
            _logger.LogError(error, "launch: bad request for {Agent}", AgentKinds.Code(request.Agent));
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    /// <summary>
    ///     A new agent's folder becomes the last folder: the default while none is pinned. Resumes and sign-ins do not
    ///     count.
    /// </summary>
    private void RememberFolder(string folder)
    {
        if (state.Config.LastFolder == folder) return;

        try
        {
            state.UpdateConfig(state.Config with { LastFolder = folder });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The agent runs; only the default for the next one stays as it was.
            _logger.LogError(error, "config: could not save the last folder");
        }
    }

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    public string AutomaticTerminal()
    {
        return LinuxTerminal(null);
    }

    private ITerminalCommands Terminals()
    {
        return TerminalCommands.For(shell.Os, shell.Os == HostOs.Linux ? LinuxTerminal(state.Config.TerminalApp) : null);
    }

    private static string LinuxTerminal(string? configured)
    {
        return LinuxTerminals.Resolve(configured, Environment.GetEnvironmentVariable("TERMINAL"),
            program => LinuxTerminals.IsOnPath(program, Environment.GetEnvironmentVariable("PATH")));
    }

    /// <summary>
    ///     True when the process started; otherwise the error is shown. macOS's osascript is followed to its end: when it
    ///     could not open Terminal (the Automation permission refused, its question unanswered), that is shown too.
    /// </summary>
    private bool Start(ProcessStartSpec spec, string errorTitle)
    {
        var error = spec.FileName == MacTerminalCommands.OsaScript
            ? _launcher.StartWatched(spec, result => ShowScriptFailure(result, errorTitle))
            : _launcher.Start(spec);
        if (error is not null)
        {
            _ = InfoAsync(errorTitle, error);
            return false;
        }

        return true;
    }

    /// <summary>Called off the UI thread when osascript ended with an error.</summary>
    private void ShowScriptFailure(CommandResult result, string errorTitle)
    {
        var (title, message) = AutomationConsent.FromLaunchFailure(result) switch
        {
            AutomationPermission.Denied => (T.TerminalNotAllowed, T.TerminalNotAllowedText),
            AutomationPermission.NoAnswer => (T.TerminalNoAnswer, T.TerminalNoAnswerText),
            _ => (errorTitle, result.Error.Trim())
        };
        var dispatcher = host.CardWindow?.Dispatcher ?? Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            _logger.LogError("launch: no dispatcher to tell about the failed osascript");
            return;
        }

        dispatcher.Dispatch(() => _ = InfoAsync(title, message));
    }
}