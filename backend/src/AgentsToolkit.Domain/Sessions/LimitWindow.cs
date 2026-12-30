namespace AgentsToolkit.Domain.Sessions;

public enum LimitWindow
{
    FiveHour,
    Weekly,

    /// <summary>A 30-day window (Codex's free plan meters only this one).</summary>
    Monthly
}