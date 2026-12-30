using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Storage.Agy;

namespace AgentsToolkit.Sandbox.Clients.Backends;

/// <summary>
///     The Antigravity CLI's traffic, approximately as the real one sends it: Google's Code Assist service
///     (<c>https://cloudcode-pa.googleapis.com/v1internal:…</c>) — <c>loadCodeAssist</c> at start (the plan tier),
///     <c>streamGenerateContent?alt=sse</c> for a turn, <c>retrieveUserQuota</c> after it (the status line's quota) —
///     with the sign-in's bearer token; its usage statistics to Clearcut (<c>https://play.googleapis.com/log</c>) unless
///     <c>disable_telemetry</c> is set or the session runs with <c>--disable-telemetry</c>; and the updater's manifest
///     unless AGY_CLI_DISABLE_AUTO_UPDATE is set.
/// </summary>
public sealed class AgyBackend(Cloud cloud, AgyHome home, string conversationId, string version, bool telemetryFlagOff)
{
    public bool TelemetryEnabled => !telemetryFlagOff && home.Setting("disable_telemetry")?.GetValue<bool>() != true;

    private static Dictionary<string, string> Auth => new() { ["authorization"] = "Bearer emulated-google-access-token" };

    public const string CodeAssist = "https://cloudcode-pa.googleapis.com";
    public const string Clearcut = "https://play.googleapis.com/log?format=json&hasfast=true";
    public const string Updater = "https://antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/";

    /// <summary>The plan tier the service reports for the signed-in user.</summary>
    public async Task<string?> LoadCodeAssistAsync()
    {
        using var response = await cloud.PostJsonAsync(cloud.Map(CodeAssist + "/v1internal:loadCodeAssist"), new JsonObject
        {
            ["metadata"] = new JsonObject
                { ["ideType"] = "ANTIGRAVITY_CLI", ["platform"] = Platform(), ["pluginType"] = "GEMINI" }
        }, Auth);
        if (response is not { IsSuccessStatusCode: true }) return null;

        var answer = JsonNode.Parse(await response.Content.ReadAsStringAsync());
        return answer?["currentTier"]?["id"]?.GetValue<string>();
    }

    public async Task<TurnReply> TurnAsync(string model, string prompt, string reply, long contextTokens)
    {
        var headers = EmulatorHints.For(reply, contextTokens);
        foreach (var (name, value) in Auth) headers[name] = value;
        using var response = await cloud.PostJsonAsync(cloud.Map(CodeAssist + "/v1internal:streamGenerateContent?alt=sse"),
            new JsonObject
            {
                ["model"] = model,
                ["project"] = "emulated-project",
                ["user_prompt_id"] = $"{conversationId}########{Guid.NewGuid():N}",
                ["request"] = new JsonObject
                {
                    ["contents"] = new JsonArray(new JsonObject
                    {
                        ["role"] = "user", ["parts"] = new JsonArray(new JsonObject { ["text"] = prompt })
                    }),
                    ["session_id"] = conversationId
                }
            }, headers);
        if (response is null) return TurnReply.Offline(reply, contextTokens);

        long? used = null;
        var text = "";
        if (response.IsSuccessStatusCode)
            await foreach (var (_, data) in Cloud.ReadEventsAsync(response))
            {
                var chunk = data["response"] ?? data;
                foreach (var part in chunk["candidates"]?[0]?["content"]?["parts"]?.AsArray() ?? [])
                    text += part?["text"]?.GetValue<string>() ?? "";
                used = chunk["usageMetadata"]?["promptTokenCount"]?.GetValue<long>() ?? used;
            }

        return new TurnReply((int)response.StatusCode, text, used, await QuotaAsync());
    }

    /// <summary>One usage-statistics event, logged to Clearcut as the CLI's log source.</summary>
    public async Task SendTelemetryAsync(string eventName, JsonObject metadata)
    {
        if (!TelemetryEnabled) return;

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var extension = new JsonObject
        {
            ["event_name"] = eventName,
            ["conversation_id"] = conversationId,
            ["client_version"] = version,
            ["event_metadata"] = metadata.DeepClone()
        };
        using var response = await cloud.PostJsonAsync(cloud.Map(Clearcut), new JsonArray(new JsonObject
        {
            ["log_source_name"] = "CONCORD",
            ["request_time_ms"] = now,
            ["client_info"] = new JsonObject { ["client_type"] = "ANTIGRAVITY_CLI" },
            ["log_event"] = new JsonArray(new JsonObject
                { ["event_time_ms"] = now, ["source_extension_json"] = extension.ToJsonString() })
        }));
    }

    /// <summary>The background updater's look at the manifest, unless updates are frozen.</summary>
    public async Task CheckForUpdateAsync()
    {
        if (Environment.GetEnvironmentVariable("AGY_CLI_DISABLE_AUTO_UPDATE") is { Length: > 0 }) return;

        using var response = await cloud.GetAsync(cloud.Map(Updater + Platform() + ".json"));
    }

    /// <summary>retrieveUserQuota's buckets as the status line's quota map (model → remaining fraction, reset).</summary>
    private async Task<JsonObject?> QuotaAsync()
    {
        using var response = await cloud.PostJsonAsync(cloud.Map(CodeAssist + "/v1internal:retrieveUserQuota"),
            new JsonObject { ["project"] = "emulated-project" }, Auth);
        if (response is not { IsSuccessStatusCode: true }) return null;

        var quota = new JsonObject();
        foreach (var bucket in JsonNode.Parse(await response.Content.ReadAsStringAsync())?["buckets"]?.AsArray() ?? [])
            if (bucket?["modelId"]?.GetValue<string>() is { Length: > 0 } model)
                quota[model] = new JsonObject
                {
                    ["remaining_fraction"] = bucket["remainingFraction"]?.DeepClone(),
                    ["reset_time"] = bucket["resetTime"]?.DeepClone()
                };

        return quota.Count > 0 ? quota : null;
    }

    private static string Platform()
    {
        var os = Host.Current switch
        {
            HostOs.Windows => "windows",
            HostOs.MacOS => "darwin",
            _ => "linux"
        };
        var arch = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "amd64";
        return $"{os}_{arch}";
    }
}
