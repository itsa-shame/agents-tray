using AgentsTray.Core.Services.Sessions.Models;

namespace AgentsTray.UI.Components.Card.Models;

/// <param name="Group">The model pool the limit belongs to (Antigravity); shown above its first window.</param>
public sealed record LimitRow(
    string Label,
    double Percent,
    string PercentText,
    string ResetText,
    LimitLevel Level,
    string? Group = null)
{
    public LimitWindow Window { get; init; }

    /// <summary>Whether this row opens its group and shows the group's name.</summary>
    public bool ShowGroup { get; init; }

    /// <summary>The time until the reset alone ("1h 32m"), for a pool's narrow column; "reset" once reset, empty when unknown.</summary>
    public string ResetShort { get; init; } = "";

    public bool IsCaution => Level == LimitLevel.Caution;

    public bool IsCritical => Level == LimitLevel.Critical;
}