using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Domain.Config;

/// <summary>
///     The plain settings of <see cref="AppConfig" />: everything but its collections and the home folder, which is
///     never saved, and the default launch method (<see cref="LaunchApp" />) out of its <see cref="AppConfig.LaunchMethods" />.
///     Stored as one row (general_settings).
/// </summary>
public sealed record GeneralSettings(
    Language Language,
    TerminalTarget Terminal,
    string? TerminalApp,
    AgentKind DefaultAgent,
    string? PinnedFolder,
    string? LastFolder,
    TileMode? SubscriptionView,
    string? LaunchApp = null,
    StopAction StopAction = StopAction.CloseTab,
    bool SharedMemory = false,
    bool SharedToolkit = false,
    bool AgentsOpenSessions = false,
    bool AgentsRunHeadless = false,
    bool AgentsSendPrompts = false)
{
    /// <summary>What a value that is missing or not valid falls back to: the values of <see cref="AppConfig.Defaults" />.</summary>
    public static readonly GeneralSettings Default =
        new(Language.En, TerminalTarget.NewWindow, null, AgentKind.Claude, null, null, null);

    public static GeneralSettings Of(AppConfig config)
    {
        return new GeneralSettings(config.Language, config.Terminal, config.TerminalApp, config.DefaultAgent,
            config.PinnedFolder, config.LastFolder, config.SubscriptionView, config.LaunchMethods.DefaultId,
            config.StopAction, config.SharedMemory, config.SharedToolkit,
            config.AgentSessions.Open, config.AgentSessions.Headless, config.AgentSessions.Send);
    }
}
