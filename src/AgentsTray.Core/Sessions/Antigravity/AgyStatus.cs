using System.Globalization;
using System.Text.Json;
using AgentsTray.Core.IO;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Domain;

namespace AgentsTray.Core.Sessions.Antigravity;

/// <summary>One quota bucket (for example <c>gemini-5h</c>, <c>3p-weekly</c>): the share left and when it resets.</summary>
public sealed record AgyQuotaBucket(string Id, double RemainingFraction, DateTimeOffset? ResetsAt, bool Disabled);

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

/// <summary>
///     Reads the JSON the Antigravity CLI pipes to a <c>statusLine</c> command (documented at
///     antigravity.google/docs/cli/statusline): <c>conversation_id</c>, <c>conversation_title</c>,
///     <c>cwd</c>, <c>workspace</c>, <c>agent_state</c>, <c>tool_confirmation_pending</c>,
///     <c>context_window</c>, <c>model</c>, <c>quota</c>, <c>plan_tier</c>.
/// </summary>
public static class AgyStatusParser
{
    private const int MaxTextLength = 200;
    private const int MaxBuckets = 32;

    /// <param name="geminiDir">The agent process's --gemini_dir (a subscription's folder); null for its own folder.</param>
    public static AgyStatusRecord? Parse(string json, DateTimeOffset now, int? pid, long? procStart,
        DateTimeOffset? startedAt, string? geminiDir = null)
    {
        using var document = JsonRead.TryParse(json);
        if (document is null || !document.RootElement.IsObject()) return null;

        var root = document.RootElement;
        var conversation = root.Str("conversation_id") ?? root.Str("session_id");
        var conversationId = Ids.IsSessionId(conversation) ? conversation : null;
        var key = conversationId ?? (pid is > 0 ? KeyForProcess(pid.Value) : null);
        var cwd = SessionFileParser.CleanPath(root.Obj("workspace")?.Str("project_dir")) is { Length: > 0 } project
            ? project
            : SessionFileParser.CleanPath(root.Str("cwd"));
        if (key is null || cwd.Length == 0) return null;

        var context = root.Obj("context_window");
        long? window = context?.Long("context_window_size") is > 0 and var size ? size : null;
        return new AgyStatusRecord(
            key,
            conversationId,
            Cap(root.Str("conversation_title")?.Trim()),
            cwd,
            StatusOf(root.Str("agent_state"), root.Bool("tool_confirmation_pending") == true),
            Cap(root.Obj("model")?.Str("display_name") ?? root.Obj("model")?.Str("id")),
            context?.Num("used_percentage") is { } percent ? Math.Clamp(percent, 0, 100) : null,
            context?.Obj("current_usage") is { } usage ? ContextMath.UsedTokens(usage) : null,
            window,
            Quota(root.Obj("quota"), now),
            Cap(root.Str("plan_tier")),
            pid,
            procStart,
            startedAt,
            now,
            geminiDir is not null && Path.IsPathFullyQualified(geminiDir)
                ? SystemProcessLister.Normalize(geminiDir)
                : null);
    }

    public static string KeyForProcess(int pid)
    {
        return "pid-" + pid.ToString(CultureInfo.InvariantCulture);
    }

    internal static SessionStatus StatusOf(string? state, bool confirmationPending)
    {
        return confirmationPending
            ? SessionStatus.Waiting
            : state switch
            {
                "working" or "tool_use" or "reviewing" => SessionStatus.Busy,
                "idle" or "error" or "initializing" or "authenticating" => SessionStatus.Idle,
                _ => SessionStatus.Unknown
            };
    }

    internal static IReadOnlyList<AgyQuotaBucket> Quota(JsonElement? quota, DateTimeOffset now)
    {
        if (quota is not { } map) return [];

        var buckets = new List<AgyQuotaBucket>();
        foreach (var property in map.EnumerateObject().Take(MaxBuckets))
        {
            var bucket = property.Value;
            if (!Ids.IsSessionId(property.Name) || bucket.Num("remaining_fraction") is not { } fraction) continue;

            DateTimeOffset? resets = DateTimeOffset.TryParse(bucket.Str("reset_time"), out var time) ? time
                : bucket.Num("reset_in_seconds") is >= 0 and < 400 * 86_400 and var seconds ? now.AddSeconds(seconds)
                : null;
            buckets.Add(new AgyQuotaBucket(property.Name, Math.Clamp(fraction, 0, 1), resets,
                bucket.Bool("disabled") == true));
        }

        return buckets;
    }

    private static string? Cap(string? text)
    {
        return string.IsNullOrEmpty(text) ? null : text.Length > MaxTextLength ? text[..MaxTextLength] : text;
    }
}