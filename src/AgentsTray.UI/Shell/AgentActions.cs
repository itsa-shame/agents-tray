using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.Models;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Card;
using AgentsTray.UI.Platform;
using AgentsTray.UI.Presentation;
using AgentsTray.UI.Text;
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
public sealed partial class AgentActions(
    IPlatformShell shell,
    ISettingsService settings,
    IInstallationService installations,
    ISubscriptionsService subscriptions,
    ILaunchService launches,
    ICardHost host,
    ILoggerFactory loggers)
    : ICardActions
{
    private Texts T => settings.Texts;

    /// <summary>The installed agents, from the card's last snapshot; until the first one, every agent.</summary>
    public Func<IReadOnlyList<AgentKind>> InstalledAgents { get; init; } = () => AgentKinds.All;

    private readonly ILogger<AgentActions> _logger = loggers.CreateLogger<AgentActions>();

    /// <summary>"New agent" with a tile selected: its agent, on that subscription for Claude.</summary>
    public void NewAgent(AccountRow tile, string? folder)
    {
        Launch(tile.NewAgentRequest(folder ?? settings.Config.DefaultFolder));
    }

    /// <summary>
    ///     OK / Apply in the settings: saves every drafted change at once (the controller then
    ///     registers changed shortcuts), then makes a drafted Claude subscription the default one.
    /// </summary>
    public void ApplySettings(SettingsDraft draft)
    {
        if (!Change(() => settings.Apply(draft))) return;

        if (draft.Default is { } choice && AgentKinds.HasSubscriptions(choice.Agent) &&
            subscriptions.Accounts.DefaultFor(choice.Agent).Id != choice.Id)
            _ = ApplyAsync(() => subscriptions.SetDefault(choice.Id));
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
        Launch(new LaunchRequest(settings.Config.DefaultFolder, AccountsState.MainIdOf(agent), null, agent, true));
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
                : subscriptions.Accounts.Default.Id,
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
        if (string.IsNullOrEmpty(folder))
        {
            _ = InfoAsync(T.ActionError, "");
            return;
        }

        Tell(launches.OpenFolder(folder), T.ActionError);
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
        Tell(launches.SetupToken(), T.LaunchError);
    }

    /// <summary>Renames a subscription (the settings); the error text, or null when it was renamed and saved.</summary>
    public string? RenameAccount(string id, string name)
    {
        try
        {
            var result = subscriptions.Rename(id, name);
            return result.IsOk ? null : T.ErrorText(result.Error!.Value);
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
            await ApplyAsync(() => subscriptions.Remove(row.Id));
    }

    /// <summary>What the agent's main folder has to copy into a new subscription's folder (Codex, Antigravity).</summary>
    public IReadOnlyList<SeedItem> SeedChoices(AgentKind agent)
    {
        return subscriptions.SeedChoices(agent);
    }

    /// <summary>
    ///     Adds a Codex or Antigravity subscription: creates its folder with the chosen items copied from the main one (for
    ///     Antigravity also the status line), saves it, then opens its sign-in there (<c>codex login</c>; <c>agy</c>, which
    ///     asks on start). Returns the error text, or null when it was added.
    /// </summary>
    public async Task<string?> AddFolderAccountAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items)
    {
        AccountsChange result;
        try
        {
            result = await subscriptions.AddWithFolderAsync(agent, name, items);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not set up the {Agent} folder", AgentKinds.Code(agent));
            return $"{T.ActionError}: {error.Message}";
        }

        if (!result.IsOk) return T.ErrorText(result.Error!.Value);

        Launch(new LaunchRequest(settings.Config.DefaultFolder, result.Value!.Accounts[^1].Id, null, agent, true));
        return null;
    }

    public async Task<string?> AddAccountAsync(string name, string token)
    {
        AccountsChange result;
        try
        {
            result = await subscriptions.AddWithTokenAsync(name, token);
        }
        catch (Exception error) when (error is TokenProtectionException or CryptographicException
                                          or PlatformNotSupportedException)
        {
            _logger.LogError(error, "accounts: could not protect the token");
            return $"{T.ActionError}: {error.Message}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not save");
            return $"{T.ActionError}: {error.Message}";
        }

        return result.IsOk ? null : T.ErrorText(result.Error!.Value);
    }

    /// <summary>A tile's menu: hides the tile or sets its background (tile_looks).</summary>
    public void SetTileLook(string id, TileLook look)
    {
        Change(() => settings.SetTileLook(id, look));
    }

    /// <summary>A recent session's pin (pinned_sessions): to the top of Recent, or off it.</summary>
    public void TogglePinnedSession(RecentRow row)
    {
        Change(() => settings.TogglePinnedSession(row.ToSession()));
    }

    /// <summary>A history tab's menu (history_folders): pins, unpins or hides a project folder.</summary>
    public void SetHistoryFolders(HistoryFolders folders)
    {
        Change(() => settings.SetHistoryFolders(folders));
    }

    /// <summary>The view menu's "Show hidden tiles": every hidden tile back, backgrounds kept.</summary>
    public void ShowAllTiles()
    {
        Change(settings.ShowAllTiles);
    }

    /// <summary>The subscriptions as tiles, icons or a list (general_settings.subscription_view).</summary>
    public void SetSubscriptionView(TileMode view)
    {
        Change(() => settings.SetSubscriptionView(view));
    }

    public void OpenDataFolder()
    {
        Directory.CreateDirectory(settings.Paths.DataDir);
        OpenFolder(settings.Paths.DataDir);
    }

    public async Task<string?> PickFolderAsync()
    {
        using (host.HoldOpen())
        {
            return host.PickerOwner is { } window
                ? await shell.PickFolderAsync(window, settings.Config.DefaultFolder)
                : null;
        }
    }

    /// <summary>The default agent (an installed one, <see cref="AgentKinds.LaunchDefault" />) on its default subscription.</summary>
    public void NewAgent(string? folder)
    {
        NewAgent(folder, AgentKinds.LaunchDefault(settings.Config.DefaultAgent, InstalledAgents()));
    }

    /// <summary>The agent on its default subscription.</summary>
    public void NewAgent(string? folder, AgentKind agent)
    {
        Launch(new LaunchRequest(folder ?? settings.Config.DefaultFolder, DefaultAccountId(agent), null, agent));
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
        Change(() => settings.PinFolder(folder));
    }

    /// <summary>"Default folder" → "Choose folder…": pins the picked folder.</summary>
    public async Task ChoosePinnedFolderAsync()
    {
        if (await PickFolderAsync() is { } folder) PinFolder(folder);
    }

    /// <summary>Saves a global shortcut (null clears it); the controller registers the new set.</summary>
    public void SetHotkey(HotkeyAction action, Hotkey? hotkey)
    {
        Change(() => settings.SetHotkey(action, hotkey));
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
        if (AgentKinds.HasSubscriptions(row.Agent) && subscriptions.Accounts.DefaultFor(row.Agent).Id != row.Id)
            _ = ApplyAsync(() => subscriptions.SetDefault(row.Id));
    }

    public void SetLanguage(Language language)
    {
        Change(() => settings.SetLanguage(language));
    }

    /// <summary>Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one.</summary>
    public void SetTerminal(TerminalTarget terminal)
    {
        Change(() => settings.SetTerminal(terminal));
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
        return AgentKinds.HasSubscriptions(agent) ? subscriptions.Accounts.DefaultFor(agent).Id : subscriptions.Accounts.Default.Id;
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

        await ApplyAsync(() => subscriptions.Remove(row.Id));
        if (!deleteFolder || subscriptions.Accounts.Find(row.Id) is not null) return;

        try
        {
            await subscriptions.DeleteFolderAsync(row.Agent, row.Id);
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
        Change(() => settings.SetDefaultAgent(agent));
    }

    private async Task<bool> ConfirmAsync(string title, string message, string confirm)
    {
        using (host.HoldOpen())
        {
            return await host.DialogPage().DisplayAlertAsync(title, message, confirm, T.Cancel);
        }
    }

    /// <summary>Tells why a terminal did not open; true when it did.</summary>
    private bool Tell(LaunchOutcome outcome, string errorTitle)
    {
        switch (outcome)
        {
            case LaunchOutcome.Started:
                return true;
            case LaunchOutcome.AgentNotFound notFound:
                _ = InfoAsync(string.Format(T.AgentNotFound, AgentKinds.DisplayName(notFound.Agent)), notFound.Command);
                break;
            case LaunchOutcome.ClaudeNotFound:
                _ = InfoAsync(T.ClaudeNotFound);
                break;
            case LaunchOutcome.FolderMissing missing:
                _ = InfoAsync(errorTitle, missing.Folder);
                break;
            case LaunchOutcome.CliMissing missing:
                _ = InfoAsync(errorTitle, missing.Path);
                break;
            case LaunchOutcome.Failed failed:
                _ = InfoAsync(errorTitle, failed.Error);
                break;
        }

        return false;
    }

    /// <summary>A change to the settings; one that cannot be saved is told in a dialog (the service logged it).</summary>
    private bool Change(Action change)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _ = InfoAsync(T.ActionError, error.Message);
            return false;
        }
    }

    /// <summary>A change to the subscriptions: a rule's refusal or a failed save is told in a dialog.</summary>
    private async Task ApplyAsync(Func<AccountsChange> change)
    {
        try
        {
            var result = change();
            if (!result.IsOk) await InfoAsync(T.ErrorText(result.Error!.Value));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "accounts: could not save");
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    private void Launch(LaunchRequest request)
    {
        Tell(launches.Launch(request), T.LaunchError);
    }

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    public string AutomaticTerminal()
    {
        return launches.AutomaticTerminal();
    }

    /// <summary>macOS: osascript could not open Terminal (raised off the UI thread by the launch service).</summary>
    public void TellScriptFailure(CommandResult result)
    {
        var (title, message) = AutomationConsent.FromLaunchFailure(result) switch
        {
            AutomationPermission.Denied => (T.TerminalNotAllowed, T.TerminalNotAllowedText),
            AutomationPermission.NoAnswer => (T.TerminalNoAnswer, T.TerminalNoAnswerText),
            _ => (T.LaunchError, result.Error.Trim())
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