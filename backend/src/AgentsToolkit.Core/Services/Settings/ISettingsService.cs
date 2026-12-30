using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Settings;

/// <summary>
///     The app's settings: those in use, and each change, saved before it is published (<see cref="AppState.Changed" />).
///     A change that changes nothing is not saved; one that cannot be saved is logged and thrown
///     (<see cref="IOException" />, <see cref="UnauthorizedAccessException" />), and the settings stay as they were.
/// </summary>
public interface ISettingsService
{
    AppConfig Config { get; }

    AppPaths Paths { get; }

    /// <summary>OK / Apply in the settings: every drafted change at once.</summary>
    void Apply(SettingsDraft draft);

    void SetLanguage(Language language);

    /// <summary>Windows Terminal: new agents and resumed sessions in a new window or a tab of the last one.</summary>
    void SetTerminal(TerminalTarget terminal);

    /// <summary>A global shortcut; null clears it.</summary>
    void SetHotkey(HotkeyAction action, Hotkey? hotkey);

    /// <summary>Hides a tile or sets its background; <paramref name="key" /> names the subscription (<see cref="Domain.Accounts.SubscriptionKeys" />).</summary>
    void SetTileLook(string key, TileLook look);

    /// <summary>Every hidden tile back, backgrounds kept.</summary>
    void ShowAllTiles();

    /// <summary>The subscriptions as tiles, icons or a list.</summary>
    void SetSubscriptionView(TileMode view);

    /// <summary>The folder new agents always start in; null = the last one used.</summary>
    void PinFolder(string? folder);

    /// <summary>A new agent's folder: the default while none is pinned.</summary>
    void RememberFolder(string folder);

    /// <summary>The agent "New agent" starts.</summary>
    void SetDefaultAgent(AgentKind agent);

    /// <summary>The history's project folders: pinned, hidden.</summary>
    void SetHistoryFolders(HistoryFolders folders);

    void SetHiddenFolders(HiddenFolders folders);

    /// <summary>Pins a recent session to the top of Recent, or unpins it.</summary>
    void TogglePinnedSession(RecentSession session);

    /// <summary>
    ///     A subscription's own launch configuration: an id, <see cref="AgentsToolkit.Domain.Launch.AgentLaunchConfigs.NoneChoice" />,
    ///     or null to follow the agent's default.
    /// </summary>
    void SetSubscriptionConfig(AgentKind agent, string accountId, string? choice);

    /// <summary>
    ///     The subscription's own launch method (an app's code), or null so it follows the default;
    ///     <paramref name="key" /> names the subscription (<see cref="Domain.Accounts.SubscriptionKeys" />).
    /// </summary>
    void SetSubscriptionLaunch(AgentKind agent, string key, string? appId);

    /// <summary>Shared memory wanted on this computer or not (the backend's memory host starts or stops the store).</summary>
    void SetSharedMemory(bool enabled);

    /// <summary>The shared toolkit enabled on this computer or not (the backend's toolkit host follows it).</summary>
    void SetSharedToolkit(bool enabled);

    /// <summary>The agent's choices on the versions page: the install the tray runs and the version it is frozen at.</summary>
    void SetVersionPref(AgentKind agent, AgentVersionPref pref);

    /// <summary>What agents may do with other agents on this machine (a server follows the computer that links it).</summary>
    void SetAgentSessions(AgentSessions allowed);
}