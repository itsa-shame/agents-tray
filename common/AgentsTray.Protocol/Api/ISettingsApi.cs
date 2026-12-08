using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The settings: each change is saved, then published through <see cref="IBackendState" />; one that cannot be saved
///     leaves the state as it was and throws <see cref="BackendException" /> (<see cref="BackendErrorCode.Storage" />).
/// </summary>
public interface ISettingsApi
{
    /// <summary>OK / Apply in the settings: every drafted change in one save.</summary>
    Task ApplyAsync(SettingsDraft draft);

    Task SetLanguageAsync(Language language);

    Task SetTerminalAsync(TerminalTarget terminal);

    Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey);

    Task SetTileLookAsync(string id, TileLook look);

    Task ShowAllTilesAsync();

    Task SetSubscriptionViewAsync(TileMode view);

    /// <summary>New agents start in <paramref name="folder" />; null = in the last folder.</summary>
    Task PinFolderAsync(string? folder);

    Task SetDefaultAgentAsync(AgentKind agent);

    Task SetHistoryFoldersAsync(HistoryFolders folders);

    Task TogglePinnedSessionAsync(RecentSession session);

    Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice);

    Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref);

    /// <summary>The subscription's own launch method (an app's code), or null to follow the default.</summary>
    Task SetSubscriptionLaunchAsync(AgentKind agent, string accountId, string? appId);
}
