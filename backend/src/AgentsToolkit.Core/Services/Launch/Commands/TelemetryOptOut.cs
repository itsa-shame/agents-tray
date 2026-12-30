using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Telemetry;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Commands;

/// <summary>
///     The agent's telemetry turned off as the settings say (<see cref="TelemetryChoices" />): a Claude Code variable set
///     to <c>1</c> over whatever the configuration or the environment says, Codex's <c>-c analytics.enabled=false</c>
///     before its other arguments (a top-level option: <c>login</c> and <c>resume</c> take it too). Sign-ins get it as well.
/// </summary>
public static class TelemetryOptOut
{
    public static ProcessStartSpec Apply(ProcessStartSpec spec, AgentKind agent, TelemetryChoices choices)
    {
        var off = choices.OffFor(agent);
        if (off.Count == 0) return spec;

        var environment = new Dictionary<string, string?>(spec.Environment, StringComparer.OrdinalIgnoreCase);
        List<string> leading = [];
        foreach (var item in off)
        {
            if (item.Variable is { } variable) environment[variable] = TelemetrySwitch.VariableValue;
            if (item.ConfigOverride is { } value) leading.AddRange([TelemetrySwitch.ConfigFlag, value]);
        }

        return spec with { Arguments = [.. leading, .. spec.Arguments], Environment = environment };
    }
}
