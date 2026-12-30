using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Telemetry;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>telemetry_allowed: a telemetry switch the person left on (<see cref="TelemetryChoices" />), by its id.</summary>
internal sealed class TelemetryAllowanceEntity
{
    public required string SwitchId { get; set; }

    /// <summary>The allowance; null for an id the tray does not know.</summary>
    public TelemetryAllowance? ToAllowance()
    {
        return TelemetrySwitches.IsKnown(SwitchId) ? new TelemetryAllowance(SwitchId) : null;
    }

    public static TelemetryAllowanceEntity From(TelemetryAllowance allowance)
    {
        return new TelemetryAllowanceEntity { SwitchId = allowance.SwitchId };
    }
}
