namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <param name="Monthly">A 30-day window: the only one Codex's free plan meters.</param>
public sealed record CodexRateLimits(
    CodexRateWindow? FiveHour,
    CodexRateWindow? Weekly,
    string? PlanType,
    DateTimeOffset ObservedAt,
    CodexRateWindow? Monthly = null);