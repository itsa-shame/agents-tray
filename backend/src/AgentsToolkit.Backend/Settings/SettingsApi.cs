using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Backend.Settings;

/// <summary>
///     The settings API over the settings service: each change saved, then published, on the caller's thread (as the
///     state's changes were before); a failed save is a <see cref="AgentsToolkit.Protocol.BackendException" />. How a
///     server's tile looks, where it launches and the pins of its sessions are the local user's choices, saved here by the
///     subscription's key (the machine must be stored); a machine's launch-configuration choices and version choices are
///     its own (<see cref="IMachineSettings" />): a server's live in its database.
/// </summary>
/// <param name="cli">The CLI an entry of the tray's MCP server runs.</param>
internal sealed class SettingsApi(ISettingsService settings, MachineHosts hosts, MachineRouter router, string cli)
    : ISettingsApi
{
    /// <summary>The draft's launch configurations are this computer's, or nothing of it is saved.</summary>
    public Task ApplyAsync(SettingsDraft draft)
    {
        var configs = draft.Launch?.Agents.Values ?? [];
        return configs.Any(agent => !MachineRouter.IsLocal(agent.MachineId))
            ? Task.FromException(new BackendException(BackendErrorCode.MachineUnavailable,
                "The settings draft holds this computer's launch configurations only."))
            : Change(() => settings.Apply(draft));
    }

    public Task SetLanguageAsync(Language language)
    {
        return Change(() => settings.SetLanguage(language));
    }

    public Task SetTerminalAsync(TerminalTarget terminal)
    {
        return Change(() => settings.SetTerminal(terminal));
    }

    public Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey)
    {
        return Change(() => settings.SetHotkey(action, hotkey));
    }

    public Task SetTileLookAsync(string? machineId, string id, TileLook look)
    {
        return OnStored(machineId, () => settings.SetTileLook(SubscriptionKeys.Of(machineId, id), look));
    }

    public Task ShowAllTilesAsync()
    {
        return Change(settings.ShowAllTiles);
    }

    public Task SetSubscriptionViewAsync(TileMode view)
    {
        return Change(() => settings.SetSubscriptionView(view));
    }

    public Task PinFolderAsync(string? folder)
    {
        return Change(() => settings.PinFolder(folder));
    }

    public Task SetDefaultAgentAsync(AgentKind agent)
    {
        return Change(() => settings.SetDefaultAgent(agent));
    }

    public Task SetHistoryFoldersAsync(HistoryFolders folders)
    {
        return Change(() => settings.SetHistoryFolders(folders));
    }

    public Task SetHiddenFoldersAsync(HiddenFolders folders)
    {
        return Change(() => settings.SetHiddenFolders(folders));
    }

    /// <summary>A pin keeps its session's machine.</summary>
    public Task TogglePinnedSessionAsync(RecentSession session)
    {
        return OnStored(session.MachineId, () => settings.TogglePinnedSession(session));
    }

    public Task SetSubscriptionConfigAsync(string? machineId, AgentKind agent, string accountId, string? choice)
    {
        return hosts.Settings(machineId).SetSubscriptionConfigAsync(agent, accountId, choice);
    }

    public Task SetSubscriptionLaunchAsync(string? machineId, AgentKind agent, string accountId, string? appId)
    {
        return OnStored(machineId,
            () => settings.SetSubscriptionLaunch(agent, SubscriptionKeys.Of(machineId, accountId), appId));
    }

    public Task SetVersionPrefAsync(string? machineId, AgentKind agent, AgentVersionPref pref)
    {
        return hosts.Settings(machineId).SetVersionPrefAsync(agent, pref);
    }

    public Task<AgentTokenText> AgentTokenAsync(string id)
    {
        var config = settings.Config;
        return config.AgentTokens.Find(id) is { } token && config.AgentTokenSecrets.Of(id) is { } secret
            ? Task.FromResult(new AgentTokenText(secret, ToolsServer.For(cli, token.Allowed, secret)?.ToJson() ?? ""))
            : Task.FromException<AgentTokenText>(
                new BackendException(BackendErrorCode.InvalidArgument, "There is no such token."));
    }

    /// <summary>A local choice about a machine: this computer, or a stored server (connected or not).</summary>
    private Task OnStored(string? machineId, Action change)
    {
        return router.Unknown(machineId) is { } unknown ? Task.FromException(unknown) : Change(change);
    }

    private static Task Change(Action change)
    {
        return BackendErrors.Now(change);
    }
}
