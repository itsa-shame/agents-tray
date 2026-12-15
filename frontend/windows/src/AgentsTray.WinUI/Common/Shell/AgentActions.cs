using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Common.Platform;
using AgentsTray.WinUI.Components.Card.Helpers;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Card.ViewModels;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Subscriptions.ViewModels;
using AgentsTray.WinUI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     What the card and the tray menu can do, over the backend. Failures are logged and told to the user; an action
///     without a result starts its call and tells its outcome when it arrives.
/// </summary>
public sealed partial class AgentActions(
    IPlatformShell shell,
    IBackend backend,
    ICardHost host,
    IDialogs dialogs,
    ILoggerFactory loggers)
    : ICardActions, IAddSubscriptionActions
{
    private Texts T => State.Texts;

    private IBackendState State => backend.State;

    /// <summary>The installed agents, from the card's last snapshot; until the first one, every agent.</summary>
    public Func<IReadOnlyList<AgentKind>> InstalledAgents { get; init; } = () => AgentKinds.All;

    private readonly ILogger<AgentActions> _logger = loggers.CreateLogger<AgentActions>();

    /// <summary>The launch calls the card gave up (their placeholder ids): their answer, an error included, is not told.</summary>
    private readonly ConcurrentDictionary<string, bool> _cancelledCalls = new(StringComparer.Ordinal);

    /// <summary>An agent's launch started (on the UI thread): its id, until <c>launch.settled</c> names it.</summary>
    public event Action<string>? LaunchStarted;

    /// <summary>
    ///     A launch's call returned: the id <see cref="LaunchStarted" /> gave it while the call was on its way (a server's
    ///     launch waits there for its folder's first pass).
    /// </summary>
    public event Action<string>? LaunchCallReturned;

    /// <summary>
    ///     "New agent" with a tile selected: its agent, on that subscription for Claude; a server that cannot be reached
    ///     now says why instead (the folder menu's entries come here too).
    /// </summary>
    public void NewAgent(AccountRow tile, string? folder)
    {
        if (!tile.IsAvailable)
        {
            _ = InfoAsync(T.LaunchError, tile.UnavailableText);
            return;
        }

        Launch(tile.NewAgentRequest(folder ?? State.Config.DefaultFolder));
    }

    /// <summary>
    ///     OK / Apply in the settings: saves every drafted change at once (the controller then
    ///     registers changed shortcuts), then makes a drafted Claude subscription the default one.
    /// </summary>
    public void ApplySettings(SettingsDraft draft)
    {
        _ = ApplySettingsAsync(draft);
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
    ///     Signs the main Codex or Antigravity subscription of a machine in, in a terminal in the default folder: <c>codex
    ///     login</c>, or <c>agy</c>, which asks to sign in on start (a server's through ssh there). The tile appears once
    ///     the card sees the login.
    /// </summary>
    public void SignIn(string? machineId, AgentKind agent)
    {
        Launch(new LaunchRequest(State.Config.DefaultFolder, AccountsState.MainIdOf(agent), null, agent, true)
            { MachineId = MachineIds.IsLocal(machineId) ? null : machineId });
    }

    /// <summary>
    ///     A Claude session resumes on the default subscription; a Codex or Antigravity one in the folder of the
    ///     subscription that holds it.
    /// </summary>
    public void Resume(RecentRow row)
    {
        if (row.ResumeFolder is not { } folder)
        {
            // A server's session whose folder is no longer mapped: there is no local folder to start it through.
            _ = InfoAsync(T.LaunchError, Texts.Fill(T.ResumeNotMapped, row.Cwd));
            return;
        }

        // A session in a subscription's own folder resumes there; one of Claude's main folder on its default subscription
        // (a token runs there too).
        var claude = State.Accounts.Default;
        Launch(new LaunchRequest(folder,
            row.Agent != AgentKind.Claude || row.AccountId is not null
                ? row.AccountId ?? AccountsState.MainIdOf(row.Agent)
                : (claude.IsLocal ? row.IsLocal : claude.MachineId == row.MachineId) && !claude.HasFolder
                    ? claude.Id
                    : AccountsState.MainId,
            row.SessionId, row.Agent) { MachineId = row.MachineId });
    }

    /// <summary>
    ///     Brings a session's terminal forward: the session's runner (a session the tray started) selects its tab and names
    ///     the window, which this process, having the user's click, brings to the front; for any other session the window
    ///     is looked for here. A server's session is shown by a terminal here (its local runner): that one is brought
    ///     forward, and a detached one (no terminal shows it) gets a terminal attached again.
    /// </summary>
    public async Task FocusAsync(SessionRow row)
    {
        if (!row.IsLocal)
        {
            await FocusServerSessionAsync(row);
            return;
        }

        var watch = Stopwatch.StartNew();
        var outcome = await AskRunnerAsync(row.MachineId, row.Pid);
        bool focused;
        try
        {
            focused = outcome.Handled
                ? outcome.Window is not { } window || await Task.Run(() => shell.ActivateWindow(window))
                : await Task.Run(() => shell.FocusSession(row.Pid));
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or IOException
                                          or COMException)
        {
            _logger.LogError(error, "focus: pid {Pid}", row.Pid);
            focused = false;
        }

        _logger.LogInformation("focus: pid {Pid} {Result} through {Path} in {Ms} ms", row.Pid,
            focused ? "brought forward" : "not found", outcome.Handled ? "its runner" : "a window search",
            watch.ElapsedMilliseconds);
        if (!focused) await InfoAsync(T.WindowNotFound, row.Title);
    }

    /// <summary>
    ///     A server's session: attached again when detached; else its local runner selects its tab (a pid here would be
    ///     another process, so no window is looked for).
    /// </summary>
    private async Task FocusServerSessionAsync(SessionRow row)
    {
        if (row.Detached)
        {
            var attach = backend.Sessions.AttachAsync(row.MachineId, row.Pid);
            if (await TellAsync(attach, T.LaunchError) && attach.Result is LaunchOutcome.Started { LaunchId: { } id })
                LaunchStarted?.Invoke(id);
            return;
        }

        var outcome = await AskRunnerAsync(row.MachineId, row.Pid);
        var focused = false;
        try
        {
            focused = outcome is { Handled: true, Window: { } window } && await Task.Run(() => shell.ActivateWindow(window));
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or IOException
                                          or COMException)
        {
            _logger.LogError(error, "focus: server {Machine} pid {Pid}", row.MachineId, row.Pid);
        }

        _logger.LogInformation("focus: server {Machine} pid {Pid} {Result}", row.MachineId, row.Pid,
            focused || outcome.Handled ? "brought forward" : "shown by no terminal here");
    }

    private async Task<SessionFocusOutcome> AskRunnerAsync(string? machineId, int pid)
    {
        try
        {
            return await backend.Sessions.FocusAsync(machineId, pid);
        }
        catch (BackendException error)
        {
            _logger.LogWarning("focus: the runner of pid {Pid} could not be asked: {Message}", pid, error.Message);
            return SessionFocusOutcome.NotHandled;
        }
    }

    public void OpenFolder(string? folder)
    {
        if (string.IsNullOrEmpty(folder))
        {
            _ = InfoAsync(T.ActionError, "");
            return;
        }

        _ = TellAsync(backend.Launch.OpenFolderAsync(folder), T.ActionError);
    }

    public async Task StopAsync(SessionRow row)
    {
        if (!await ConfirmAsync(T.StopTitle, string.Format(T.StopText, row.Title), T.StopSession)) return;

        try
        {
            var outcome = await backend.Sessions.StopAsync(
                new SessionStop(row.Pid, row.ProcStart, row.StartedAt, row.SessionId) { MachineId = row.MachineId });
            if (outcome is SessionStopOutcome.Failed failed) await InfoAsync(T.ActionError, failed.Error);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "stop: pid {Pid}", row.Pid);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    public void OpenSetupToken(string? machineId)
    {
        _ = TellAsync(backend.Launch.SetupTokenAsync(machineId ?? MachineIds.Local), T.LaunchError);
    }

    /// <summary>Renames a machine's subscription; the error text, or null when it was renamed and saved.</summary>
    public async Task<string?> RenameAccountAsync(string? machineId, string id, string name)
    {
        try
        {
            var result = await backend.Subscriptions.RenameAsync(machineId ?? MachineIds.Local, id, name);
            return result.IsOk ? null : T.ErrorText(result.Error!.Value);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not save");
            return $"{T.ActionError}: {error.Message}";
        }
    }

    public Task<string?> RenameMainAsync(string? machineId, AgentKind agent, string name)
    {
        return RenameAccountAsync(machineId, AccountsState.MainIdOf(agent), name);
    }

    /// <summary>The name of the agent's master on the machine as the forms show it; empty when the machine lists none.</summary>
    public string MasterName(string? machineId, AgentKind agent)
    {
        return State.Accounts.MasterOn(machineId, agent) is { } master ? T.AccountName(master) : "";
    }

    /// <summary>Makes the subscription its agent's master; returns the error text, or null when it is the master now.</summary>
    public async Task<string?> SetMasterAsync(string? machineId, string id)
    {
        try
        {
            var result = await backend.Subscriptions.SetMasterAsync(machineId ?? MachineIds.Local, id);
            return result.IsOk ? null : T.ErrorText(result.Error!.Value);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not change the master");
            return $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>
    ///     What a sync with the master would change (<paramref name="items" /> null: every item of the agent); the
    ///     report, or the error text.
    /// </summary>
    public async Task<SyncAnswer> SyncPreviewAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items)
    {
        try
        {
            return new SyncAnswer(
                await backend.Subscriptions.SyncPreviewAsync(machineId ?? MachineIds.Local, id, direction, items), null);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not compare with the master");
            return new SyncAnswer(null, $"{T.ActionError}: {error.Message}");
        }
    }

    /// <summary>Mirrors the chosen items between the subscription and the master; the report, or the error text.</summary>
    public async Task<SyncAnswer> SyncAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem> items)
    {
        try
        {
            return new SyncAnswer(
                await backend.Subscriptions.SyncAsync(machineId ?? MachineIds.Local, id, direction, items), null);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not sync with the master");
            return new SyncAnswer(null, $"{T.ActionError}: {error.Message}");
        }
    }

    /// <summary>
    ///     Removes a subscription after asking; for one with a folder of its own the answer also says whether its folder
    ///     goes too.
    /// </summary>
    public async Task RemoveAccountAsync(AccountRow row)
    {
        if (row.HasFolder)
        {
            await RemoveFolderAccountAsync(row);
            return;
        }

        if (await ConfirmAsync(T.RemoveTitle, string.Format(T.RemoveText, row.Name), T.RemoveAccount))
            await ApplyAsync(() => backend.Subscriptions.RemoveAsync(row.MachineId, row.Id));
    }

    /// <summary>What the agent's main folder has to copy into a new subscription's folder (Codex, Antigravity).</summary>
    public async Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent)
    {
        try
        {
            return await backend.Subscriptions.SeedChoicesAsync(machineId ?? MachineIds.Local, agent);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not read the {Agent} folder", AgentKinds.Code(agent));
            return [];
        }
    }

    /// <summary>
    ///     Adds a Codex or Antigravity subscription: creates its folder with the chosen items copied from the main one (for
    ///     Antigravity also the status line), saves it, then opens its sign-in there (<c>codex login</c>; <c>agy</c>, which
    ///     asks on start). Returns the error text, or null when it was added.
    /// </summary>
    public async Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items)
    {
        AccountsChange result;
        try
        {
            result = await backend.Subscriptions.AddWithFolderAsync(machineId ?? MachineIds.Local, agent, name, items);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not set up the {Agent} folder", AgentKinds.Code(agent));
            return $"{T.ActionError}: {error.Message}";
        }

        if (!result.IsOk) return T.ErrorText(result.Error!.Value);

        Launch(new LaunchRequest(State.Config.DefaultFolder, result.Value!.Accounts[^1].Id, null, agent, true)
            { MachineId = MachineIds.IsLocal(machineId) ? null : machineId });
        return null;
    }

    public async Task<string?> AddAccountAsync(string? machineId, string name, string token)
    {
        AccountsChange result;
        try
        {
            result = await backend.Subscriptions.AddWithTokenAsync(machineId ?? MachineIds.Local, name, token);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, error.Code == BackendErrorCode.TokenProtection
                ? "accounts: could not protect the token"
                : "accounts: could not save");
            return $"{T.ActionError}: {error.Message}";
        }

        return result.IsOk ? null : T.ErrorText(result.Error!.Value);
    }

    /// <summary>A tile's menu: hides the tile or sets its background (tile_looks).</summary>
    public void SetTileLook(string? machineId, string id, TileLook look)
    {
        Change(() => backend.Settings.SetTileLookAsync(machineId, id, look));
    }

    /// <summary>A recent session's pin (pinned_sessions): to the top of Recent, or off it.</summary>
    public void TogglePinnedSession(RecentRow row)
    {
        Change(() => backend.Settings.TogglePinnedSessionAsync(row.ToSession()));
    }

    /// <summary>A history tab's menu (history_folders): pins, unpins or hides a project folder.</summary>
    public void SetHistoryFolders(HistoryFolders folders)
    {
        Change(() => backend.Settings.SetHistoryFoldersAsync(folders));
    }

    /// <summary>The folders left out of "New agent in", saved at once (the card's folder menu hides one).</summary>
    public void SetHiddenFolders(HiddenFolders folders)
    {
        Change(() => backend.Settings.SetHiddenFoldersAsync(folders));
    }

    /// <summary>The view menu's "Show hidden tiles": every hidden tile back, backgrounds kept.</summary>
    public void ShowAllTiles()
    {
        Change(backend.Settings.ShowAllTilesAsync);
    }

    /// <summary>The subscriptions as tiles, icons or a list (general_settings.subscription_view).</summary>
    public void SetSubscriptionView(TileMode view)
    {
        Change(() => backend.Settings.SetSubscriptionViewAsync(view));
    }

    public void OpenDataFolder()
    {
        _ = TellAsync(backend.Launch.OpenDataFolderAsync(), T.ActionError);
    }

    public async Task<string?> PickFolderAsync()
    {
        using (host.HoldOpen())
        {
            return host.PickerOwner is { } window
                ? await shell.PickFolderAsync(window, State.Config.DefaultFolder)
                : null;
        }
    }

    /// <summary>The default agent (an installed one, <see cref="AgentKinds.LaunchDefault" />) on its default subscription.</summary>
    public void NewAgent(string? folder)
    {
        NewAgent(folder, AgentKinds.LaunchDefault(State.Config.DefaultAgent, InstalledAgents()));
    }

    /// <summary>The agent on its default subscription.</summary>
    /// <summary>The agent on its default subscription, on that subscription's machine (a server's is refused there).</summary>
    public void NewAgent(string? folder, AgentKind agent)
    {
        var account = AgentKinds.HasSubscriptions(agent) ? State.Accounts.DefaultFor(agent) : State.Accounts.Default;
        Launch(new LaunchRequest(folder ?? State.Config.DefaultFolder, account.Id, null, agent)
            { MachineId = account.MachineId });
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
        Change(() => backend.Settings.PinFolderAsync(folder));
    }

    /// <summary>"Default folder" → "Choose folder…": pins the picked folder.</summary>
    public async Task ChoosePinnedFolderAsync()
    {
        if (await PickFolderAsync() is { } folder) PinFolder(folder);
    }

    /// <summary>Saves a global shortcut (null clears it); the controller registers the new set.</summary>
    public void SetHotkey(HotkeyAction action, Hotkey? hotkey)
    {
        Change(() => backend.Settings.SetHotkeyAsync(action, hotkey));
    }

    /// <summary>
    ///     "Default agent" in the settings: its agent becomes the default agent, and a subscription that agent's default
    ///     one.
    /// </summary>
    public void UseAccount(AccountRow row)
    {
        SelectAgent(row.Agent);
        if (AgentKinds.HasSubscriptions(row.Agent) && State.Accounts.DefaultFor(row.Agent).Key != row.Key)
            _ = ApplyAsync(() => backend.Subscriptions.SetDefaultAsync(row.MachineId, row.Id));
    }

    public void SetLanguage(Language language)
    {
        Change(() => backend.Settings.SetLanguageAsync(language));
    }

    /// <summary>Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one.</summary>
    public void SetTerminal(TerminalTarget terminal)
    {
        Change(() => backend.Settings.SetTerminalAsync(terminal));
    }

    public async Task InfoAsync(string title, string message = "")
    {
        using (host.HoldOpen())
        {
            await dialogs.AlertAsync(host.DialogRoot(), title, message, "OK");
        }
    }

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    public async Task<string> AutomaticTerminalAsync()
    {
        try
        {
            return await backend.Launch.AutomaticTerminalAsync();
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch: could not find a terminal");
            return "";
        }
    }

    /// <summary>macOS: osascript could not open Terminal (raised off the UI thread by the backend).</summary>
    public void TellScriptFailure(ScriptFailure failure)
    {
        var (title, message) = failure.Permission switch
        {
            AutomationPermission.Denied => (T.TerminalNotAllowed, T.TerminalNotAllowedText),
            AutomationPermission.NoAnswer => (T.TerminalNoAnswer, T.TerminalNoAnswerText),
            _ => (T.LaunchError, failure.Error)
        };
        if (!host.Dispatcher.TryEnqueue(() => _ = InfoAsync(title, message)))
            _logger.LogError("launch: the UI thread is gone, the failed script stays untold");
    }

    private async Task ApplySettingsAsync(SettingsDraft draft)
    {
        if (!await ChangeAsync(() => backend.Settings.ApplyAsync(draft))) return;

        // A drafted default is a subscription key: its id here, machine/id on a server.
        if (draft.Default is { } choice && AgentKinds.HasSubscriptions(choice.Agent) &&
            State.Accounts.DefaultFor(choice.Agent).Key != choice.Id && SubscriptionKeys.Split(choice.Id) is { } key)
            await ApplyAsync(() => backend.Subscriptions.SetDefaultAsync(key.MachineId ?? MachineIds.Local, key.AccountId));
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
            choice = await dialogs.ChooseAsync(host.DialogRoot(), string.Format(T.FolderRemoveTitle, row.Name),
                T.Cancel, T.FolderDelete, [keep]);
        }

        var deleteFolder = choice == T.FolderDelete;
        if (!deleteFolder && choice != keep) return;

        await ApplyAsync(() => backend.Subscriptions.RemoveAsync(row.MachineId, row.Id));
        if (!deleteFolder || State.Accounts.Find(row.MachineId, row.Id) is not null) return;

        try
        {
            await backend.Subscriptions.DeleteFolderAsync(row.MachineId, row.Agent, row.Id);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not delete the subscription folder");
            await InfoAsync(T.ActionError, string.Format(T.FolderNotDeleted, error.Message));
        }
    }

    /// <summary>Makes <paramref name="agent" /> the one "New agent" starts (saved in the settings).</summary>
    private void SelectAgent(AgentKind agent)
    {
        Change(() => backend.Settings.SetDefaultAgentAsync(agent));
    }

    private async Task<bool> ConfirmAsync(string title, string message, string confirm)
    {
        using (host.HoldOpen())
        {
            return await dialogs.ConfirmAsync(host.DialogRoot(), title, message, confirm, T.Cancel);
        }
    }

    /// <summary>Tells why a terminal did not open; true when it did.</summary>
    private async Task<bool> TellAsync(Task<LaunchOutcome> launch, string errorTitle)
    {
        LaunchOutcome outcome;
        try
        {
            outcome = await launch;
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch failed");
            outcome = new LaunchOutcome.Failed(error.Message);
        }

        switch (outcome)
        {
            case LaunchOutcome.Started:
                return true;
            case LaunchOutcome.AgentNotFound notFound:
                await InfoAsync(string.Format(T.AgentNotFound, AgentKinds.DisplayName(notFound.Agent)),
                    notFound.Command);
                break;
            case LaunchOutcome.ClaudeNotFound:
                await InfoAsync(T.ClaudeNotFound);
                break;
            case LaunchOutcome.FolderMissing missing:
                await InfoAsync(errorTitle, missing.Folder);
                break;
            case LaunchOutcome.CliMissing missing:
                await InfoAsync(errorTitle, missing.Path);
                break;
            case LaunchOutcome.AppMissing missing:
                await TellAppMissingAsync(missing);
                break;
            case LaunchOutcome.HelperMissing missing:
                await TellMethodAsync(Texts.Fill(T.HelperMissingText, missing.Name));
                break;
            case LaunchOutcome.Failed failed:
                await InfoAsync(errorTitle, failed.Error);
                break;
        }

        return false;
    }

    /// <summary>A change to the settings, started now; one that cannot be saved is told in a dialog.</summary>
    private void Change(Func<Task> change)
    {
        _ = ChangeAsync(change);
    }

    /// <summary>A change to the settings; one that cannot be saved is told in a dialog (the backend logged it).</summary>
    private async Task<bool> ChangeAsync(Func<Task> change)
    {
        try
        {
            await change();
            return true;
        }
        catch (BackendException error)
        {
            await InfoAsync(T.ActionError, error.Message);
            return false;
        }
    }

    /// <summary>A change to the subscriptions: a rule's refusal or a failed save is told in a dialog.</summary>
    private async Task ApplyAsync(Func<Task<AccountsChange>> change)
    {
        try
        {
            var result = await change();
            if (!result.IsOk) await InfoAsync(T.ErrorText(result.Error!.Value));
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not save");
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    private void Launch(LaunchRequest request)
    {
        _ = LaunchWatchedAsync(request);
    }

    /// <summary>
    ///     A launch; one that started is told by its id ("New agent" looks busy until it settles). On a server it is busy
    ///     from the call on (the call waits for the folder's first pass, which the tile shows), and a folder without a copy
    ///     there is reviewed first (the review window), mapped with the answers, then launched again once.
    /// </summary>
    private async Task LaunchWatchedAsync(LaunchRequest request)
    {
        var placeholder = request.MachineId is null ? null : "call-" + Guid.NewGuid().ToString("N");
        if (placeholder is not null)
        {
            // The call's id is the placeholder's, so the card's cancel names the call that waits on the server.
            request = request with { CallId = placeholder };
            LaunchStarted?.Invoke(placeholder);
            TellLaunchWaiting(placeholder, request);
        }

        try
        {
            if (await LaunchMappingFirstAsync(request) is not { } launch) return;

            if (placeholder is not null && _cancelledCalls.ContainsKey(placeholder))
            {
                // Cancelled while it answered: a terminal it opened runs nothing once its launch is cancelled too.
                if (launch is LaunchOutcome.Started { LaunchId: { } opened }) await CancelLaunchAsync(opened);
                return;
            }

            if (!await TellAsync(Task.FromResult(launch), T.LaunchError) || launch is not LaunchOutcome.Started started)
                return;

            if (started.LaunchId is { } id) LaunchStarted?.Invoke(id);
        }
        finally
        {
            if (placeholder is not null)
            {
                _cancelledCalls.TryRemove(placeholder, out _);
                LaunchCallReturned?.Invoke(placeholder);
            }
        }
    }

    public void CancelLaunches(IReadOnlyCollection<string> ids)
    {
        foreach (var id in ids)
        {
            _cancelledCalls[id] = true;
            _ = CancelLaunchAsync(id);
        }
    }

    /// <summary>One launch given up; the backend may not know it any more (it opened meanwhile), which needs no word.</summary>
    private async Task CancelLaunchAsync(string id)
    {
        try
        {
            var cancelled = await backend.Launch.CancelAsync(id);
            _logger.LogInformation("launch: {Id} {Result}", id, cancelled ? "cancelled" : "not waiting any more");
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch: {Id} could not be cancelled", id);
        }
    }

    /// <summary>The launch, and once more after the folder was reviewed and mapped; null when the review was cancelled.</summary>
    private async Task<LaunchOutcome?> LaunchMappingFirstAsync(LaunchRequest request)
    {
        try
        {
            var outcome = await backend.Launch.LaunchAsync(request);
            return outcome is LaunchOutcome.FolderNotMapped notMapped
                ? await MapThenLaunchAsync(request, notMapped.Review)
                : outcome;
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch failed");
            return new LaunchOutcome.Failed(error.Message);
        }
    }
}
