using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;
using AgentsTray.UI.Card;
using AgentsTray.UI.Platform;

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
public sealed class AgentActions(AppState state, IPlatformShell shell, ICardHost host, FileLog log) : ICardActions
{
    private readonly ProcessLauncher _launcher = new(shell.Os, log);

    private Texts T => state.Texts;

    public void NewAgent(string? folder) => NewAgent(folder, state.Config.DefaultAgent);

    public void NewAgent(string? folder, AgentKind agent) =>
        Launch(new LaunchRequest(folder ?? state.Config.DefaultFolder, state.Accounts.Default.Id, null, agent));

    /// <summary>"New agent" with a tile selected: its agent, on that subscription for Claude.</summary>
    public void NewAgent(AccountRow tile, string? folder) =>
        Launch(tile.NewAgentRequest(folder ?? state.Config.DefaultFolder, state.Accounts.Default.Id));

    /// <summary>The tray menu's "Choose folder…": the default agent there.</summary>
    public async Task ChooseFolderAsync()
    {
        if (await PickFolderAsync() is { } folder)
        {
            NewAgent(folder);
        }
    }

    public async Task ChooseFolderAsync(AccountRow tile)
    {
        if (await PickFolderAsync() is { } folder)
        {
            NewAgent(tile, folder);
        }
    }

    /// <summary>"Default folder": new agents always start in <paramref name="folder"/> (config defaultFolder); null = in the last folder.</summary>
    public void PinFolder(string? folder)
    {
        if (state.Config.PinnedFolder == folder)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { PinnedFolder = folder });
            log.Info(folder is null ? "config: default folder = last used" : "config: default folder pinned");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the default folder", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>"Default folder" → "Choose folder…": pins the picked folder.</summary>
    public async Task ChoosePinnedFolderAsync()
    {
        if (await PickFolderAsync() is { } folder)
        {
            PinFolder(folder);
        }
    }

    /// <summary>
    /// OK / Apply in the settings: saves every drafted change to config.json at once (the controller then
    /// registers changed shortcuts), then makes a drafted Claude subscription the default one.
    /// </summary>
    public void ApplySettings(SettingsDraft draft)
    {
        var updated = draft.ApplyTo(state.Config);
        if (updated != state.Config)
        {
            try
            {
                state.UpdateConfig(updated);
                log.Info("config: settings applied");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                log.Error("config: could not save the settings", error);
                _ = InfoAsync(T.ActionError, error.Message);
                return;
            }
        }

        if (draft.Default is { Agent: AgentKind.Claude } choice && state.Accounts.Default.Id != choice.Id)
        {
            _ = ApplyAsync(AccountOps.SetDefault(state.Accounts, choice.Id));
        }
    }

    /// <summary>Saves a global shortcut (null clears it); the controller registers the new set.</summary>
    public void SetHotkey(HotkeyAction action, Hotkey? hotkey)
    {
        if (state.Config.Hotkeys.For(action) == hotkey)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { Hotkeys = state.Config.Hotkeys.With(action, hotkey) });
            log.Info($"config: shortcut for {Hotkeys.Code(action)} {(hotkey is null ? "cleared" : "set")}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the shortcut", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    public Task<KeyChord?> RecordHotkeyAsync() => shell.RecordHotkeyAsync();

    public void CancelHotkeyRecording() => shell.CancelHotkeyRecording();

    /// <summary>
    /// Signs Codex or Antigravity in, in a terminal in the default folder: <c>codex login</c>, or <c>agy</c>,
    /// which asks to sign in on start. The tile appears once the card sees the login.
    /// </summary>
    public void SignIn(AgentKind agent) =>
        Launch(new LaunchRequest(state.Config.DefaultFolder, state.Accounts.Default.Id, null, agent, SignIn: true));

    public void Resume(RecentRow row) => Launch(new LaunchRequest(row.Cwd, state.Accounts.Default.Id, row.SessionId, row.Agent));

    public async Task FocusAsync(SessionRow row)
    {
        bool focused;
        try
        {
            focused = await Task.Run(() => shell.FocusSession(row.Pid));
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or IOException or System.Runtime.InteropServices.COMException)
        {
            log.Error($"focus: pid {row.Pid}", error);
            focused = false;
        }

        log.Info($"focus: pid {row.Pid} {(focused ? "brought forward" : "not found")}");
        if (!focused)
        {
            await InfoAsync(T.WindowNotFound, row.Title);
        }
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
        if (!await ConfirmAsync(T.StopTitle, string.Format(T.StopText, row.Title), T.StopSession))
        {
            return;
        }

        if (!ProcessProbes.For(shell.Os).IsAlive(row.Pid, row.ProcStart, row.StartedAt))
        {
            return;
        }

        try
        {
            using var process = Process.GetProcessById(row.Pid);
            process.Kill(entireProcessTree: true);
            log.Info($"stop: terminated pid {row.Pid} ({row.SessionId})");
        }
        catch (ArgumentException)
        {
            // It ended on its own meanwhile.
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            log.Error($"stop: pid {row.Pid}", error);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    public void OpenSetupToken()
    {
        var claude = ClaudeLocator.FindDefault()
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
            log.Error("setup-token: bad command", error);
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    /// <summary>"Default agent" in the settings: its agent becomes the default agent; a Claude subscription also the default subscription.</summary>
    public void UseAccount(AccountRow row)
    {
        SelectAgent(row.Agent);
        if (row.Agent == AgentKind.Claude && state.Accounts.Default.Id != row.Id)
        {
            _ = ApplyAsync(AccountOps.SetDefault(state.Accounts, row.Id));
        }
    }

    /// <summary>Renames a Claude subscription (the settings); the error text, or null when it was renamed and saved.</summary>
    public string? RenameAccount(string id, string name)
    {
        var result = AccountOps.Rename(state.Accounts, id, name);
        if (!result.IsOk)
        {
            return T.ErrorText(result.Error!.Value);
        }

        try
        {
            state.UpdateAccounts(result.Value!);
            log.Info("accounts: renamed a subscription");
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("accounts: could not save", error);
            return $"{T.ActionError}: {error.Message}";
        }
    }

    public async Task RemoveAccountAsync(AccountRow row)
    {
        if (await ConfirmAsync(T.RemoveTitle, string.Format(T.RemoveText, row.Name), T.RemoveAccount))
        {
            await ApplyAsync(AccountOps.Remove(state.Accounts, row.Id));
        }
    }

    public async Task<string?> AddAccountAsync(string name, string token)
    {
        OpResult<AccountsState> result;
        try
        {
            // The key store may ask to be unlocked (Keychain, Secret Service): not on the UI thread.
            var accounts = state.Accounts;
            result = await Task.Run(() => AccountOps.Add(accounts, name, token, TokenProtectors.ForCurrentHost(), DateTimeOffset.UtcNow));
        }
        catch (Exception error) when (error is TokenProtectionException or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            log.Error("accounts: could not protect the token", error);
            return $"{T.ActionError}: {error.Message}";
        }

        if (!result.IsOk)
        {
            return T.ErrorText(result.Error!.Value);
        }

        try
        {
            state.UpdateAccounts(result.Value!);
            log.Info("accounts: added a subscription");
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("accounts: could not save", error);
            return $"{T.ActionError}: {error.Message}";
        }
    }

    public void SetLanguage(Language language)
    {
        try
        {
            state.UpdateConfig(state.Config with { Language = language });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the language", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one.</summary>
    public void SetTerminal(TerminalTarget terminal)
    {
        if (state.Config.Terminal == terminal)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { Terminal = terminal });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the terminal", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    public void OpenDataFolder()
    {
        Directory.CreateDirectory(state.Paths.DataDir);
        OpenFolder(state.Paths.DataDir);
    }

    public async Task InfoAsync(string title, string message = "")
    {
        using (host.HoldOpen())
        {
            await host.DialogPage().DisplayAlertAsync(title, message, "OK");
        }
    }

    public async Task<string?> PickFolderAsync()
    {
        using (host.HoldOpen())
        {
            return host.PickerOwner is { } window ? await shell.PickFolderAsync(window, state.Config.DefaultFolder) : null;
        }
    }

    /// <summary>Makes <paramref name="agent"/> the one "New agent" starts (saved in config.json).</summary>
    private void SelectAgent(AgentKind agent)
    {
        if (state.Config.DefaultAgent == agent)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { DefaultAgent = agent });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the default agent", error);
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
            log.Error("accounts: could not save", error);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    private void Launch(LaunchRequest request)
    {
        if (!Directory.Exists(request.Folder))
        {
            _ = InfoAsync(T.LaunchError, request.Folder);
            return;
        }

        if (!File.Exists(shell.CliPath))
        {
            log.Error("launch: missing " + shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        // The CLI looks for the agent again inside the terminal (a macOS app gets a minimal PATH, so
        // a miss here is only final on Windows and Linux).
        if (request.Agent != AgentKind.Claude && shell.Os != HostOs.MacOS && AgentLocator.FindDefault(request.Agent) is null)
        {
            _ = InfoAsync(string.Format(T.AgentNotFound, AgentKinds.DisplayName(request.Agent)), AgentLocator.CommandName(request.Agent));
            return;
        }

        try
        {
            if (Start(Terminals().ForAgent(request, shell.CliPath, state.Config.Terminal), T.LaunchError)
                && request.ResumeSessionId is null && !request.SignIn)
            {
                RememberFolder(request.Folder);
            }
        }
        catch (ArgumentException error)
        {
            log.Error($"launch: bad request for {AgentKinds.Code(request.Agent)}", error);
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    /// <summary>A new agent's folder becomes the last folder: the default while none is pinned. Resumes and sign-ins do not count.</summary>
    private void RememberFolder(string folder)
    {
        if (state.Config.LastFolder == folder)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { LastFolder = folder });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The agent runs; only the default for the next one stays as it was.
            log.Error("config: could not save the last folder", error);
        }
    }

    private ITerminalCommands Terminals() => TerminalCommands.For(shell.Os, shell.Os == HostOs.Linux
        ? LinuxTerminals.Resolve(state.Config.TerminalApp, Environment.GetEnvironmentVariable("TERMINAL"),
            program => LinuxTerminals.IsOnPath(program, Environment.GetEnvironmentVariable("PATH")))
        : null);

    /// <summary>True when the process started; otherwise the error is shown.</summary>
    private bool Start(ProcessStartSpec spec, string errorTitle)
    {
        if (_launcher.Start(spec) is { } error)
        {
            _ = InfoAsync(errorTitle, error);
            return false;
        }

        return true;
    }
}
