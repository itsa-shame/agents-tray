namespace AgentsTray.Core.Usage;

/// <summary>One rate-limit window as Claude Code reports it to the status line.</summary>
public sealed record RateWindow(double UsedPercentage, DateTimeOffset ResetsAt);

/// <summary>What the status-line helper saves for a session each time Claude Code runs it.</summary>
public sealed record StatusRecord(
    string SessionId,
    string AccountId,
    string? Model,
    double? ContextPercent,
    long? ContextWindowSize,
    long? UsedTokens,
    RateWindow? FiveHour,
    RateWindow? SevenDay,
    DateTimeOffset ObservedAt,
    string? Cwd);
