using AgentsTray.Core.Services.Sessions.Models;

namespace AgentsTray.Core.Services.StatusLine.Models;

/// <summary>
///     What the status-line helper saves each time the Antigravity CLI runs it: one record per
///     conversation (or per process before its first conversation), with the agent process that ran it and
///     the folder it runs on (<paramref name="GeminiDir" />: its --gemini_dir, null for ~/.gemini), which tells
///     the subscription.
/// </summary>
public sealed record AgyStatusRecord(
    string Key,
    string? ConversationId,
    string? Title,
    string Cwd,
    SessionStatus Status,
    string? Model,
    double? ContextPercent,
    long? UsedTokens,
    long? WindowTokens,
    IReadOnlyList<AgyQuotaBucket> Quota,
    string? PlanTier,
    int? Pid,
    long? ProcStart,
    DateTimeOffset? StartedAt,
    DateTimeOffset ObservedAt,
    string? GeminiDir = null);