using System.Globalization;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Net;

namespace AgentsToolkit.Sandbox.Clients.Backends;

/// <summary>
///     Claude Code's traffic, approximately as the real client sends it: the Messages API
///     (<c>POST {ANTHROPIC_BASE_URL|https://api.anthropic.com}/v1/messages?beta=true</c>, streamed, with the subscription's
///     bearer token or an API key) whose <c>anthropic-ratelimit-unified-{5h,7d}-{utilization,reset}</c> headers become the
///     status line's <c>rate_limits</c>; and its telemetry — event batches to
///     <c>https://api.anthropic.com/api/event_logging/v2/batch</c> and logs to Datadog
///     (<c>https://http-intake.logs.us5.datadoghq.com/api/v2/logs</c>) — unless DISABLE_TELEMETRY, DO_NOT_TRACK or
///     CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC turns it off, as in Claude Code.
/// </summary>
public sealed class ClaudeBackend(Cloud cloud, string sessionId, string version)
{
    /// <summary>
    ///     Off when DISABLE_TELEMETRY or CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC has any value (even 0), or DO_NOT_TRACK is
    ///     true, as Claude Code decides.
    /// </summary>
    public bool TelemetryEnabled =>
        !TelemetryOff.Any(name => Environment.GetEnvironmentVariable(name) is { Length: > 0 }) &&
        Environment.GetEnvironmentVariable("DO_NOT_TRACK") is not ("1" or "true" or "TRUE" or "yes");

    public const string ApiBase = "https://api.anthropic.com";
    public const string EventLogging = "https://api.anthropic.com/api/event_logging/v2/batch";
    public const string DatadogLogs = "https://http-intake.logs.us5.datadoghq.com/api/v2/logs";

    private static readonly string[] TelemetryOff = ["DISABLE_TELEMETRY", "CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"];

    public async Task<TurnReply> TurnAsync(string model, string prompt, string reply, long contextTokens)
    {
        var url = cloud.MapBase(Environment.GetEnvironmentVariable("ANTHROPIC_BASE_URL"), ApiBase, "/v1/messages?beta=true");
        var body = new JsonObject
        {
            ["model"] = model,
            ["max_tokens"] = 32000,
            ["stream"] = true,
            ["metadata"] = new JsonObject { ["user_id"] = $"session_{sessionId}" },
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = prompt })
        };
        var headers = EmulatorHints.For(reply, contextTokens);
        headers["anthropic-version"] = "2023-06-01";
        headers["anthropic-beta"] = "claude-code-20250219,oauth-2025-04-20";
        headers["x-app"] = "cli";
        foreach (var (name, value) in Credentials()) headers[name] = value;

        using var response = await cloud.PostJsonAsync(url, body, headers);
        if (response is null) return TurnReply.Offline(reply, contextTokens);

        long? used = null;
        var text = "";
        if (response.IsSuccessStatusCode)
            await foreach (var (name, data) in Cloud.ReadEventsAsync(response))
            {
                var usage = data["message"]?["usage"] as JsonObject;
                if (name == "message_start" && usage is not null) used = Total(usage);
                if (name == "content_block_delta") text += data["delta"]?["text"]?.GetValue<string>() ?? "";
            }

        return new TurnReply((int)response.StatusCode, text, used, RateLimits(response));
    }

    /// <summary>One batch of Claude Code's internal events and the matching Datadog log lines.</summary>
    public async Task SendTelemetryAsync(string eventName, JsonObject metadata)
    {
        if (!TelemetryEnabled) return;

        var now = DateTimeOffset.UtcNow;
        var eventData = new JsonObject
        {
            ["event_name"] = eventName,
            ["client_timestamp"] = now.ToString("O"),
            ["session_id"] = sessionId,
            ["model"] = metadata["model"]?.DeepClone(),
            ["version"] = version,
            ["additional_metadata"] = metadata.DeepClone()
        };
        using var batch = await cloud.PostJsonAsync(cloud.Map(EventLogging), new JsonObject
        {
            ["events"] = new JsonArray(new JsonObject
                { ["event_type"] = "ClaudeCodeInternalEvent", ["event_data"] = eventData })
        });
        using var logs = await cloud.PostJsonAsync(cloud.Map(DatadogLogs), new JsonArray(new JsonObject
        {
            ["ddsource"] = "nodejs",
            ["service"] = "claude-code",
            ["message"] = eventName,
            ["ddtags"] = $"version:{version}",
            ["session_id"] = sessionId
        }), new Dictionary<string, string> { ["dd-api-key"] = "emulated" });
    }

    /// <summary>The status line's rate_limits from the unified limiter's headers (utilization 0–1 → percent).</summary>
    public static JsonObject? RateLimits(HttpResponseMessage response)
    {
        var limits = new JsonObject();
        foreach (var (claim, key) in new[] { ("5h", "five_hour"), ("7d", "seven_day") })
        {
            var utilization = Cloud.Header(response, $"anthropic-ratelimit-unified-{claim}-utilization");
            var reset = Cloud.Header(response, $"anthropic-ratelimit-unified-{claim}-reset");
            if (!double.TryParse(utilization, NumberStyles.Float, CultureInfo.InvariantCulture, out var used) ||
                !long.TryParse(reset, NumberStyles.None, CultureInfo.InvariantCulture, out var resetsAt))
                continue;

            limits[key] = new JsonObject
                { ["used_percentage"] = Math.Round(used * 100, 1), ["resets_at"] = resetsAt };
        }

        return limits.Count > 0 ? limits : null;
    }

    private static long Total(JsonObject usage)
    {
        return new[] { "input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens" }
            .Sum(name => usage[name]?.GetValue<long>() ?? 0);
    }

    /// <summary>The subscription's long-lived token (CLAUDE_CODE_OAUTH_TOKEN) or an API key, as headers; never logged.</summary>
    private static Dictionary<string, string> Credentials()
    {
        if (Environment.GetEnvironmentVariable("CLAUDE_CODE_OAUTH_TOKEN") is { Length: > 0 } token)
            return new Dictionary<string, string> { ["authorization"] = $"Bearer {token}" };
        if (Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") is { Length: > 0 } key)
            return new Dictionary<string, string> { ["x-api-key"] = key };

        return new Dictionary<string, string> { ["authorization"] = "Bearer emulated-oauth-token" };
    }
}
