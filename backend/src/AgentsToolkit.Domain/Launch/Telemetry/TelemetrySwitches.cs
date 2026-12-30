using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch.Telemetry;

/// <summary>
///     The telemetry the tray can turn off, per agent. Claude Code reads two variables (any value means off); Codex reads
///     <c>analytics.enabled</c>, which a project's own configuration may not set back. The Antigravity CLI keeps its
///     "Enable Telemetry" with the account (its <c>/config</c>), with no variable or flag, so it has none here.
/// </summary>
public static class TelemetrySwitches
{
    /// <summary>Claude Code's usage events; also its feature-flag fetching and the "How is Claude doing?" survey.</summary>
    public static readonly TelemetrySwitch ClaudeTelemetry =
        new("claude-telemetry", AgentKind.Claude, Variable: "DISABLE_TELEMETRY");

    /// <summary>Claude Code's error reports.</summary>
    public static readonly TelemetrySwitch ClaudeErrorReports =
        new("claude-error-reports", AgentKind.Claude, Variable: "DISABLE_ERROR_REPORTING");

    /// <summary>Codex's analytics (its built-in metrics exporter); exporters the user set up in <c>otel</c> stay.</summary>
    public static readonly TelemetrySwitch CodexAnalytics =
        new("codex-analytics", AgentKind.Codex, ConfigKey: "analytics.enabled");

    public static readonly IReadOnlyList<TelemetrySwitch> All = [ClaudeTelemetry, ClaudeErrorReports, CodexAnalytics];

    public static IReadOnlyList<TelemetrySwitch> For(AgentKind agent)
    {
        return All.Where(item => item.Agent == agent).ToList();
    }

    public static bool IsKnown(string? id)
    {
        return All.Any(item => item.Id == id);
    }
}
