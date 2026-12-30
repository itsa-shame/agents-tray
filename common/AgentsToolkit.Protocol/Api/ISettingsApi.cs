using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol.Api;

/// <summary>
///     The settings: each change is saved, then published through <see cref="IBackendState" />; one that cannot be saved
///     leaves the state as it was and throws <see cref="BackendException" /> (<see cref="BackendErrorCode.Storage" />).
///     A setting of a subscription or an install names its machine (<c>machineId</c>, null = this computer); the draft and
///     a pin carry it in their values (launch configurations, the session).
/// </summary>
public interface ISettingsApi
{
    /// <summary>OK / Apply in the settings: every drafted change in one save.</summary>
    Task ApplyAsync(SettingsDraft draft);

    Task SetLanguageAsync(Language language);

    Task SetTerminalAsync(TerminalTarget terminal);

    Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey);

    /// <summary>A subscription's tile on the card: hidden or shown, its background.</summary>
    Task SetTileLookAsync(string? machineId, string id, TileLook look);

    Task ShowAllTilesAsync();

    Task SetSubscriptionViewAsync(TileMode view);

    /// <summary>New agents start in <paramref name="folder" />; null = in the last folder.</summary>
    Task PinFolderAsync(string? folder);

    Task SetDefaultAgentAsync(AgentKind agent);

    Task SetHistoryFoldersAsync(HistoryFolders folders);

    /// <summary>The folders left out of "New agent in", saved at once (the card's folder menu hides one).</summary>
    Task SetHiddenFoldersAsync(HiddenFolders folders);

    Task TogglePinnedSessionAsync(RecentSession session);

    Task SetSubscriptionConfigAsync(string? machineId, AgentKind agent, string accountId, string? choice);

    /// <summary>The install the tray runs for the agent on the machine, and the version its updates were frozen at.</summary>
    Task SetVersionPrefAsync(string? machineId, AgentKind agent, AgentVersionPref pref);

    /// <summary>The subscription's own launch method (an app's code), or null to follow the default.</summary>
    Task SetSubscriptionLaunchAsync(string? machineId, AgentKind agent, string accountId, string? appId);

    /// <summary>
    ///     The text of a saved token for the tray's MCP server, which the user copies: the only call that gives it, the
    ///     state never carries it.
    /// </summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: no such token is saved.</exception>
    Task<AgentTokenText> AgentTokenAsync(string id);
}
