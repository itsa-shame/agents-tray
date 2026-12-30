using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Telemetry;

namespace AgentsToolkit.Domain.Config;

/// <summary>
///     config <c>telemetry</c>: the telemetry switches (<see cref="TelemetrySwitches" />) the person turned back
///     on in Settings › Configurations; every other one is off, so telemetry is off by default and a switch a later
///     version adds starts off too. Ids the tray does not know are dropped. Immutable, compared by value, order aside.
/// </summary>
public sealed class TelemetryChoices : IEquatable<TelemetryChoices>
{
    public static readonly TelemetryChoices None = new([]);

    public TelemetryChoices(IEnumerable<string> allowed)
    {
        Allowed = allowed.Where(TelemetrySwitches.IsKnown).Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>The ids of the switches left on, sorted.</summary>
    public IReadOnlyList<string> Allowed { get; }

    public bool Equals(TelemetryChoices? other)
    {
        return other is not null && Allowed.SequenceEqual(other.Allowed, StringComparer.Ordinal);
    }

    public bool IsOff(TelemetrySwitch item)
    {
        return !Allowed.Contains(item.Id, StringComparer.Ordinal);
    }

    /// <summary>The agent's switches that are off: what a launch of it turns off.</summary>
    public IReadOnlyList<TelemetrySwitch> OffFor(AgentKind agent)
    {
        return TelemetrySwitches.For(agent).Where(IsOff).ToList();
    }

    public TelemetryChoices With(TelemetrySwitch item, bool off)
    {
        if (IsOff(item) == off) return this;

        return off
            ? new TelemetryChoices(Allowed.Where(id => id != item.Id))
            : new TelemetryChoices([.. Allowed, item.Id]);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TelemetryChoices);
    }

    public override int GetHashCode()
    {
        return Allowed.Aggregate(0, (hash, id) => HashCode.Combine(hash, StringComparer.Ordinal.GetHashCode(id)));
    }

    public static bool operator ==(TelemetryChoices? left, TelemetryChoices? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(TelemetryChoices? left, TelemetryChoices? right)
    {
        return !(left == right);
    }
}

/// <summary>One of <see cref="TelemetryChoices" />, as the settings store keeps it: a switch left on.</summary>
public sealed record TelemetryAllowance(string SwitchId);
