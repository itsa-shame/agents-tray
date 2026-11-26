using System.Text;
using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Sessions.Codex;

/// <summary>The first line of a Codex rollout: which thread, where and when it started, who started it.</summary>
public sealed record CodexSessionMeta(string Id, string Cwd, DateTimeOffset StartedAt, bool IsUserThread);

/// <summary>A rate-limit window as Codex records it: percent used, window length, reset time.</summary>
public sealed record CodexRateWindow(double UsedPercent, int WindowMinutes, DateTimeOffset ResetsAt);

/// <param name="Monthly">A 30-day window: the only one Codex's free plan meters.</param>
public sealed record CodexRateLimits(CodexRateWindow? FiveHour, CodexRateWindow? Weekly, string? PlanType, DateTimeOffset ObservedAt,
    CodexRateWindow? Monthly = null);

/// <summary>What the end of a rollout says about the session.</summary>
/// <param name="Busy">A turn runs (true), none does (false), or the tail does not show (null).</param>
public sealed record CodexTailFacts(
    bool? Busy,
    long? UsedTokens,
    long? WindowTokens,
    string? Model,
    CodexRateLimits? RateLimits,
    DateTimeOffset? LastTimestamp)
{
    public static readonly CodexTailFacts Empty = new(null, null, null, null, null, null);
}

/// <summary>
/// Reads Codex rollout files (sessions/YYYY/MM/DD/rollout-*.jsonl). Each line is
/// <c>{"timestamp","type","payload"}</c>: <c>session_meta</c> first, then <c>turn_context</c>
/// (the model), <c>event_msg</c> of type <c>task_started</c>/<c>task_complete</c>/<c>turn_aborted</c>
/// (a turn running or not), <c>token_count</c> (context and rate limits) and the user's prompts —
/// <c>item_completed</c> with a <c>UserMessage</c> item in paginated rollouts (the default since
/// Codex 0.169), <c>user_message</c> in older ones.
/// </summary>
public static class CodexRolloutReader
{
    private const int MaxMetaLineBytes = 4 * 1024 * 1024;
    private const int DefaultPromptScanBytes = 2 * 1024 * 1024;
    private const int TailBytes = 512 * 1024;
    private const int MaxPromptLength = 1000;
    private const int MaxModelLength = 64;
    private const long MaxEpochSeconds = 253_402_300_799;
    private const int DayMinutes = 24 * 60;
    private const int MonthlyFromMinutes = 20 * DayMinutes;
    private const string RequestMarker = "## My request:";
    private const string CodexLimitId = "codex";

    public static CodexSessionMeta? ReadMeta(string path)
    {
        try
        {
            using var reader = OpenText(path);
            var line = ReadLimitedLine(reader, MaxMetaLineBytes);
            return line is null ? null : ParseMeta(line);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static CodexSessionMeta? ParseMeta(string line)
    {
        using var document = JsonRead.TryParse(line);
        if (document is null || document.RootElement.Str("type") != "session_meta" || document.RootElement.Obj("payload") is not { } payload)
        {
            return null;
        }

        var id = payload.Str("id") ?? payload.Str("session_id");
        var cwd = SessionFileParser.CleanPath(payload.Str("cwd"));
        if (!Ids.IsSessionId(id) || cwd.Length == 0)
        {
            return null;
        }

        var started = DateTimeOffset.TryParse(payload.Str("timestamp") ?? document.RootElement.Str("timestamp"), out var time)
            ? time
            : DateTimeOffset.UnixEpoch;
        // Sub-agents and reviews run as threads of their own inside the parent's process.
        var threadSource = payload.Str("thread_source");
        // A sub-agent's source is an object ({"subagent": …}); older rollouts have no source at all.
        var isUser = (threadSource is null or "user")
            && (!payload.TryGetProperty("source", out var source) || source.ValueKind != JsonValueKind.Object)
            && payload.Str("parent_thread_id") is null;
        return new CodexSessionMeta(id!, cwd, started, isUser);
    }

    /// <summary>The first prompt the user typed, from the head of the rollout.</summary>
    public static string? ReadFirstPrompt(string path, int maxBytes = DefaultPromptScanBytes)
    {
        try
        {
            using var reader = OpenText(path);
            long consumed = 0;
            while (consumed < maxBytes && reader.ReadLine() is { } line)
            {
                consumed += line.Length + 1;
                if (!line.Contains("\"user_message\"", StringComparison.Ordinal) && !line.Contains("\"UserMessage\"", StringComparison.Ordinal))
                {
                    continue;
                }

                if (PromptOf(line) is { } prompt)
                {
                    return prompt;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Unreadable or gone: the title falls back to the folder.
        }

        return null;
    }

    public static CodexTailFacts ReadTail(string path)
    {
        try
        {
            return FromLines(TailReader.Read(path, TailBytes).Lines);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return CodexTailFacts.Empty;
        }
    }

    /// <summary>The newest value of each fact, walking the lines backwards.</summary>
    public static CodexTailFacts FromLines(IReadOnlyList<string> lines)
    {
        bool? busy = null;
        long? used = null;
        long? window = null;
        var hasContext = false;
        string? model = null;
        CodexRateLimits? limits = null;
        DateTimeOffset? last = null;
        for (var i = lines.Count - 1; i >= 0; i--)
        {
            if (busy is not null && hasContext && model is not null && limits is not null && last is not null)
            {
                break;
            }

            using var document = JsonRead.TryParse(lines[i]);
            if (document is null || !document.RootElement.IsObject())
            {
                continue;
            }

            var root = document.RootElement;
            var timestamp = DateTimeOffset.TryParse(root.Str("timestamp"), out var parsed) ? parsed : (DateTimeOffset?)null;
            last ??= timestamp;
            var payload = root.Obj("payload");
            switch (root.Str("type"))
            {
                case "turn_context" when model is null:
                    model = Cap(payload?.Str("model"), MaxModelLength);
                    break;
                case "event_msg" when payload is { } message:
                    switch (message.Str("type"))
                    {
                        case "task_started" or "turn_started":
                            busy ??= true;
                            break;
                        case "task_complete" or "turn_complete" or "turn_aborted":
                            busy ??= false;
                            break;
                        case "token_count":
                            if (!hasContext && message.Obj("info") is { } info)
                            {
                                hasContext = true;
                                used = info.Obj("last_token_usage")?.Long("total_tokens");
                                window = info.Long("model_context_window") is > 0 and var size ? size : null;
                            }

                            limits ??= RateLimits(message.Obj("rate_limits"), timestamp ?? DateTimeOffset.UnixEpoch);
                            break;
                        case "thread_settings_applied" when model is null:
                            model = Cap(message.Obj("thread_settings")?.Str("model"), MaxModelLength);
                            break;
                    }

                    break;
            }
        }

        return new CodexTailFacts(busy, used, window, model, limits, last);
    }

    /// <summary>
    /// The default ("codex") limit family only: Codex keeps the last family it heard of, which can
    /// be a model-specific one. Windows are told apart by length: under a day the 5-hour one, under
    /// 20 days the weekly one (10080 minutes), longer the monthly one (43200 minutes, the free plan).
    /// </summary>
    internal static CodexRateLimits? RateLimits(JsonElement? limits, DateTimeOffset observedAt)
    {
        if (limits is not { } value || value.Str("limit_id") is { } id && id != CodexLimitId)
        {
            return null;
        }

        var windows = new[] { Window(value.Obj("primary")), Window(value.Obj("secondary")) }.OfType<CodexRateWindow>().ToList();
        if (windows.Count == 0)
        {
            return null;
        }

        var fiveHour = windows.Where(w => w.WindowMinutes < DayMinutes).MinBy(w => w.WindowMinutes);
        var weekly = windows.Where(w => w.WindowMinutes is >= DayMinutes and < MonthlyFromMinutes).MaxBy(w => w.WindowMinutes);
        var monthly = windows.Where(w => w.WindowMinutes >= MonthlyFromMinutes).MaxBy(w => w.WindowMinutes);
        return new CodexRateLimits(fiveHour, weekly, Cap(value.Str("plan_type"), 32), observedAt, monthly);
    }

    private static CodexRateWindow? Window(JsonElement? window)
    {
        if (window is not { } value)
        {
            return null;
        }

        var used = value.Num("used_percent");
        var minutes = value.Long("window_minutes");
        var resets = value.Num("resets_at");
        if (used is null || minutes is not (> 0 and <= 366 * 24 * 60) || resets is not (> 0 and <= MaxEpochSeconds))
        {
            return null;
        }

        return new CodexRateWindow(Math.Max(0, used.Value), (int)minutes.Value, DateTimeOffset.FromUnixTimeSeconds((long)resets.Value));
    }

    internal static string? PromptOf(string line)
    {
        using var document = JsonRead.TryParse(line);
        if (document is null || document.RootElement.Str("type") != "event_msg" || document.RootElement.Obj("payload") is not { } payload)
        {
            return null;
        }

        var text = payload.Str("type") switch
        {
            "user_message" => payload.Str("message"),
            "item_completed" when payload.Obj("item") is { } item && item.Str("type") == "UserMessage" => TextOf(item),
            _ => null,
        };
        return CleanPrompt(text);
    }

    /// <summary>Without the "# Files mentioned by the user" preamble some clients wrap a request in.</summary>
    internal static string? CleanPrompt(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var marker = text.IndexOf(RequestMarker, StringComparison.Ordinal);
        var request = (marker >= 0 ? text[(marker + RequestMarker.Length)..] : text).Trim();
        return request.Length == 0 ? null : Cap(request, MaxPromptLength);
    }

    private static string? TextOf(JsonElement item)
    {
        if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var parts = content.EnumerateArray()
            .Where(part => part.Str("type") == "text")
            .Select(part => part.Str("text"))
            .OfType<string>()
            .ToList();
        return parts.Count == 0 ? null : string.Join("\n", parts);
    }

    private static string? Cap(string? text, int max) => text is null ? null : text.Length > max ? text[..max] : text;

    private static StreamReader OpenText(string path) =>
        new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);

    /// <summary>The first line, or null when it is longer than <paramref name="maxChars"/> (a broken file).</summary>
    private static string? ReadLimitedLine(StreamReader reader, int maxChars)
    {
        var builder = new StringBuilder();
        int next;
        while ((next = reader.Read()) >= 0)
        {
            if (next == '\n')
            {
                break;
            }

            if (builder.Length >= maxChars)
            {
                return null;
            }

            builder.Append((char)next);
        }

        var line = builder.ToString().TrimEnd('\r');
        return line.Length == 0 ? null : line;
    }
}
