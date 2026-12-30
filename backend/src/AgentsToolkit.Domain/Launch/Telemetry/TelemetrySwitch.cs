using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Configurations;

namespace AgentsToolkit.Domain.Launch.Telemetry;

/// <summary>
///     Something an agent reports to its maker that the tray turns off for a launch, and how: an environment variable set
///     to <c>1</c> (<see cref="Variable" />) or a key of the agent's configuration given on its command line as
///     <c>-c key=false</c> (<see cref="ConfigKey" />). <see cref="Id" /> is what the settings keep.
/// </summary>
public sealed record TelemetrySwitch(string Id, AgentKind Agent, string? Variable = null, string? ConfigKey = null)
{
    /// <summary>The value a variable gets: the agents read any value as "off".</summary>
    public const string VariableValue = "1";

    /// <summary>Codex's option for one configuration key, taken before any subcommand.</summary>
    public const string ConfigFlag = "-c";

    /// <summary>What the agent receives, for the page: <c>DISABLE_TELEMETRY=1</c> or <c>-c analytics.enabled=false</c>.</summary>
    public string Setting => Variable is { } variable
        ? variable + "=" + VariableValue
        : ConfigFlag + " " + ConfigOverride;

    /// <summary>The clients' text naming what it turns off: <c>Telemetry</c> + the id in Pascal case.</summary>
    public string LabelKey => "Telemetry" + KnownFlags.Pascal(Id);

    /// <summary>The value of <see cref="ConfigFlag" />: <c>key=false</c>; null for a variable.</summary>
    public string? ConfigOverride => ConfigKey is { } key ? key + "=false" : null;
}
