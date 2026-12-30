using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Models;

using AgentsToolkit.Protocol.Rpc;
namespace AgentsToolkit.Client.Api;

internal sealed class RemoteSettingsApi(RemoteBackend backend) : ISettingsApi
{
    public Task ApplyAsync(SettingsDraft draft)
    {
        return backend.CallAsync(BackendProtocol.SettingsApply, RpcArgs.Of("draft", draft));
    }

    public Task SetLanguageAsync(Language language)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetLanguage, RpcArgs.Of("language", language));
    }

    public Task<AgentTokenText> AgentTokenAsync(string id)
    {
        return backend.CallAsync<AgentTokenText>(BackendProtocol.SettingsAgentToken, RpcArgs.Of("id", id));
    }

    public Task SetTerminalAsync(TerminalTarget terminal)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetTerminal, RpcArgs.Of("terminal", terminal));
    }

    public Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetHotkey, RpcArgs.Of("action", action, "hotkey", hotkey));
    }

    public Task SetTileLookAsync(string? machineId, string id, TileLook look)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetTileLook,
            RpcArgs.Of("machineId", machineId, "id", id, "look", look));
    }

    public Task ShowAllTilesAsync()
    {
        return backend.CallAsync(BackendProtocol.SettingsShowAllTiles, null);
    }

    public Task SetSubscriptionViewAsync(TileMode view)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetSubscriptionView, RpcArgs.Of("view", view));
    }

    public Task PinFolderAsync(string? folder)
    {
        return backend.CallAsync(BackendProtocol.SettingsPinFolder, RpcArgs.Of("folder", folder));
    }

    public Task SetDefaultAgentAsync(AgentKind agent)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetDefaultAgent, RpcArgs.Of("agent", agent));
    }

    public Task SetHistoryFoldersAsync(HistoryFolders folders)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetHistoryFolders, RpcArgs.Of("folders", folders));
    }

    public Task SetHiddenFoldersAsync(HiddenFolders folders)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetHiddenFolders, RpcArgs.Of("folders", folders));
    }

    public Task TogglePinnedSessionAsync(RecentSession session)
    {
        return backend.CallAsync(BackendProtocol.SettingsTogglePinnedSession, RpcArgs.Of("session", session));
    }

    public Task SetSubscriptionConfigAsync(string? machineId, AgentKind agent, string accountId, string? choice)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetSubscriptionConfig,
            RpcArgs.Of("machineId", machineId, "agent", agent, "accountId", accountId, "choice", choice));
    }

    public Task SetVersionPrefAsync(string? machineId, AgentKind agent, AgentVersionPref pref)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetVersionPref,
            RpcArgs.Of("machineId", machineId, "agent", agent, "pref", pref));
    }

    public Task SetSubscriptionLaunchAsync(string? machineId, AgentKind agent, string accountId, string? appId)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetSubscriptionLaunch,
            RpcArgs.Of("machineId", machineId, "agent", agent, "accountId", accountId, "appId", appId));
    }
}
