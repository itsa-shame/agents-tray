using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Persistence.Entities.Settings;

/// <summary>
///     general_settings: the plain settings, one row. Values are the codes config.json had (<c>en</c>, <c>newTab</c>,
///     <c>claude</c>, <c>icons</c>), each checked as it is read, so a code a later version drops falls back to its
///     default.
/// </summary>
internal sealed class GeneralSettingsEntity
{
    /// <summary>Always <see cref="SingleId" />: a check constraint keeps the table to one row.</summary>
    public int Id { get; set; } = SingleId;

    public required string Language { get; set; }

    public required string Terminal { get; set; }

    public string? TerminalApp { get; set; }

    public required string DefaultAgent { get; set; }

    public string? PinnedFolder { get; set; }

    public string? LastFolder { get; set; }

    public string? SubscriptionView { get; set; }

    /// <summary>The default launch method's code; null = the system's terminal.</summary>
    public string? LaunchApp { get; set; }

    /// <summary>What Stop closes: <c>closeTab</c> (also for null), <c>closeWindow</c>.</summary>
    public string? StopAction { get; set; }

    /// <summary>Shared memory is enabled on this computer.</summary>
    public bool SharedMemory { get; set; }

    /// <summary>The shared toolkit is enabled on this computer (schema 12).</summary>
    public bool SharedToolkit { get; set; }

    /// <summary>On a server: its agents may open sessions of other agents (schema 13).</summary>
    public bool AgentsOpenSessions { get; set; }

    /// <summary>On a server: its agents may run other agents without a terminal (schema 13).</summary>
    public bool AgentsRunHeadless { get; set; }

    /// <summary>On a server: its agents may send the prompt of a session they open (schema 14).</summary>
    public bool AgentsSendPrompts { get; set; }

    public const int SingleId = 1;

    /// <summary>The settings; each value that is not valid reads as its <see cref="GeneralSettings.Default" />.</summary>
    public GeneralSettings ToGeneralSettings()
    {
        var defaults = GeneralSettings.Default;
        return new GeneralSettings(
            LanguageCodes.Parse(Language),
            TerminalTargets.Parse(Terminal) ?? defaults.Terminal,
            ValueChecks.Trimmed(TerminalApp, ValueChecks.MaxTerminalAppLength),
            AgentKinds.Parse(DefaultAgent) ?? defaults.DefaultAgent,
            ValueChecks.FullPath(PinnedFolder),
            ValueChecks.FullPath(LastFolder),
            SubscriptionViews.Parse(SubscriptionView),
            LaunchAppIds.IsId(LaunchApp) ? LaunchApp : null,
            StopActions.Parse(StopAction) ?? defaults.StopAction,
            SharedMemory,
            SharedToolkit,
            AgentsOpenSessions,
            AgentsRunHeadless,
            AgentsSendPrompts);
    }

    public static GeneralSettingsEntity From(GeneralSettings settings)
    {
        return new GeneralSettingsEntity
        {
            Language = LanguageCodes.Code(settings.Language),
            Terminal = TerminalTargets.Code(settings.Terminal),
            TerminalApp = settings.TerminalApp,
            DefaultAgent = AgentKinds.Code(settings.DefaultAgent),
            PinnedFolder = settings.PinnedFolder,
            LastFolder = settings.LastFolder,
            SubscriptionView = settings.SubscriptionView is { } view ? SubscriptionViews.Code(view) : null,
            LaunchApp = settings.LaunchApp,
            StopAction = StopActions.Code(settings.StopAction),
            SharedMemory = settings.SharedMemory,
            SharedToolkit = settings.SharedToolkit,
            AgentsOpenSessions = settings.AgentsOpenSessions,
            AgentsRunHeadless = settings.AgentsRunHeadless,
            AgentsSendPrompts = settings.AgentsSendPrompts
        };
    }
}
