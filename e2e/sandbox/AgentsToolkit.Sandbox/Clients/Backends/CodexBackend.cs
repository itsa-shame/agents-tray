using System.Globalization;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Storage.Codex;

namespace AgentsToolkit.Sandbox.Clients.Backends;

/// <summary>
///     Codex's traffic, approximately as the real CLI sends it: with a ChatGPT sign-in the Responses API at
///     <c>{chatgpt_base_url|https://chatgpt.com/backend-api}/codex/responses</c> (with an API key
///     <c>{openai_base_url|https://api.openai.com/v1}/responses</c>; both are config.toml keys), streamed, its
///     <c>x-codex-{primary,secondary}-…</c> headers and in-stream <c>codex.rate_limits</c> event (the plan) becoming the
///     rollout's <c>rate_limits</c>; the analytics events
///     (<c>…/codex/analytics-events/events</c>) and OTLP metrics (<c>https://ab.chatgpt.com/otlp/v1/metrics</c>) unless
///     <c>[analytics] enabled = false</c>; and the update check (<c>https://api.github.com/repos/openai/codex/releases/latest</c>)
///     unless <c>check_for_update_on_startup = false</c>.
/// </summary>
public sealed class CodexBackend(Cloud cloud, CodexHome home, string threadId, string version)
{
    public bool AnalyticsEnabled => !home.IsOff("analytics", "enabled");

    private string ChatGptBaseUrl => home.Setting("chatgpt_base_url") ?? ChatGptBase;

    public const string ChatGptBase = "https://chatgpt.com/backend-api";
    public const string ApiBase = "https://api.openai.com/v1";
    public const string Metrics = "https://ab.chatgpt.com/otlp/v1/metrics";
    public const string LatestRelease = "https://api.github.com/repos/openai/codex/releases/latest";

    public async Task CheckForUpdateAsync()
    {
        if (home.Setting("check_for_update_on_startup") == "false") return;

        using var response = await cloud.GetAsync(cloud.Map(LatestRelease),
            new Dictionary<string, string> { ["accept"] = "application/vnd.github+json" });
    }

    public async Task<TurnReply> TurnAsync(string model, string prompt, string reply, long contextTokens)
    {
        var chatGpt = home.SignedInWithChatGpt() || Environment.GetEnvironmentVariable("OPENAI_API_KEY") is not { Length: > 0 };
        var url = chatGpt
            ? cloud.MapBase(home.Setting("chatgpt_base_url"), ChatGptBase, "/codex/responses")
            : cloud.MapBase(home.Setting("openai_base_url"), ApiBase, "/responses");
        var headers = EmulatorHints.For(reply, contextTokens);
        headers["authorization"] = chatGpt
            ? "Bearer emulated-chatgpt-access-token"
            : $"Bearer {Environment.GetEnvironmentVariable("OPENAI_API_KEY")}";
        headers["originator"] = "codex_cli_rs";
        headers["session_id"] = threadId;
        headers["version"] = version;
        if (chatGpt) headers["chatgpt-account-id"] = "emulated-account";

        var body = new JsonObject
        {
            ["model"] = model,
            ["instructions"] = "You are Codex.",
            ["input"] = new JsonArray(new JsonObject
            {
                ["type"] = "message", ["role"] = "user",
                ["content"] = new JsonArray(new JsonObject { ["type"] = "input_text", ["text"] = prompt })
            }),
            ["stream"] = true,
            ["store"] = false,
            ["prompt_cache_key"] = threadId
        };
        using var response = await cloud.PostJsonAsync(url, body, headers);
        if (response is null) return TurnReply.Offline(reply, contextTokens);

        long? used = null;
        string? plan = null;
        var text = "";
        if (response.IsSuccessStatusCode)
            await foreach (var (name, data) in Cloud.ReadEventsAsync(response))
                switch (data["type"]?.GetValue<string>() ?? name)
                {
                    case "codex.rate_limits":
                        plan = data["plan_type"]?.GetValue<string>();
                        break;
                    case "response.output_text.delta":
                        text += data["delta"]?.GetValue<string>() ?? "";
                        break;
                    case "response.completed":
                        used = data["response"]?["usage"]?["total_tokens"]?.GetValue<long>();
                        break;
                }

        var limits = RateLimits(response);
        if (limits is not null && plan is not null) limits["plan_type"] = plan;
        return new TurnReply((int)response.StatusCode, text, used, limits);
    }

    /// <summary>The analytics event of a finished turn and its OTLP metric, as Codex reports them.</summary>
    public async Task SendTelemetryAsync(string eventType, string model, long tokens)
    {
        if (!AnalyticsEnabled) return;

        var now = DateTimeOffset.UtcNow;
        using var events = await cloud.PostJsonAsync(cloud.Map(ChatGptBaseUrl + "/codex/analytics-events/events"),
            new JsonObject
            {
                ["events"] = new JsonArray(new JsonObject
                {
                    ["event_type"] = eventType,
                    ["event_params"] = new JsonObject
                    {
                        ["thread_id"] = threadId, ["model"] = model, ["total_tokens"] = tokens,
                        ["cli_version"] = version, ["originator"] = "codex_cli_rs"
                    },
                    ["timestamp"] = now.ToUnixTimeMilliseconds()
                })
            });
        using var metrics = await cloud.PostJsonAsync(cloud.Map(Metrics), new JsonObject
        {
            ["resourceMetrics"] = new JsonArray(new JsonObject
            {
                ["resource"] = new JsonObject
                {
                    ["attributes"] = new JsonArray(new JsonObject
                        { ["key"] = "service.name", ["value"] = new JsonObject { ["stringValue"] = "codex_cli_rs" } })
                },
                ["scopeMetrics"] = new JsonArray(new JsonObject
                {
                    ["metrics"] = new JsonArray(new JsonObject
                    {
                        ["name"] = "codex.turn.tokens",
                        ["sum"] = new JsonObject
                        {
                            ["dataPoints"] = new JsonArray(new JsonObject
                                { ["asInt"] = tokens, ["timeUnixNano"] = now.ToUnixTimeMilliseconds() * 1_000_000 })
                        }
                    })
                })
            })
        }, new Dictionary<string, string> { ["statsig-api-key"] = "client-emulated" });
    }

    /// <summary>The rollout's rate_limits from the backend's headers (the default "codex" limit family).</summary>
    public static JsonObject? RateLimits(HttpResponseMessage response)
    {
        var limits = new JsonObject { ["limit_id"] = "codex" };
        foreach (var name in new[] { "primary", "secondary" })
        {
            var used = Cloud.Header(response, $"x-codex-{name}-used-percent");
            var minutes = Cloud.Header(response, $"x-codex-{name}-window-minutes");
            var reset = Cloud.Header(response, $"x-codex-{name}-reset-at");
            if (!double.TryParse(used, NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) ||
                !long.TryParse(minutes, NumberStyles.None, CultureInfo.InvariantCulture, out var window) ||
                !long.TryParse(reset, NumberStyles.None, CultureInfo.InvariantCulture, out var resetsAt))
                continue;

            limits[name] = new JsonObject
                { ["used_percent"] = percent, ["window_minutes"] = window, ["resets_at"] = resetsAt };
        }

        return limits.Count > 1 ? limits : null;
    }
}
