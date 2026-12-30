namespace AgentsToolkit.Core.Services.StatusLine.Models;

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