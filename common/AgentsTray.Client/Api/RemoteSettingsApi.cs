using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Client.Api;

internal sealed class RemoteSettingsApi(RemoteBackend backend) : ISettingsApi
{
    public Task ApplyAsync(SettingsDraft draft)
    {
        return backend.CallAsync(BackendProtocol.SettingsApply, new { draft });
    }

    public Task SetLanguageAsync(Language language)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetLanguage, new { language });
    }

    public Task SetTerminalAsync(TerminalTarget terminal)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetTerminal, new { terminal });
    }

    public Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetHotkey, new { action, hotkey });
    }

    public Task SetTileLookAsync(string id, TileLook look)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetTileLook, new { id, look });
    }

    public Task ShowAllTilesAsync()
    {
        return backend.CallAsync(BackendProtocol.SettingsShowAllTiles, null);
    }

    public Task SetSubscriptionViewAsync(TileMode view)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetSubscriptionView, new { view });
    }

    public Task PinFolderAsync(string? folder)
    {
        return backend.CallAsync(BackendProtocol.SettingsPinFolder, new { folder });
    }

    public Task SetDefaultAgentAsync(AgentKind agent)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetDefaultAgent, new { agent });
    }

    public Task SetHistoryFoldersAsync(HistoryFolders folders)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetHistoryFolders, new { folders });
    }

    public Task TogglePinnedSessionAsync(RecentSession session)
    {
        return backend.CallAsync(BackendProtocol.SettingsTogglePinnedSession, new { session });
    }

    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetSubscriptionConfig, new { agent, accountId, choice });
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return backend.CallAsync(BackendProtocol.SettingsSetVersionPref, new { agent, pref });
    }
}
