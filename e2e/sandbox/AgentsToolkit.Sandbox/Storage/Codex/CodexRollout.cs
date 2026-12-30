using System.Globalization;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Storage.Codex;

/// <summary>
///     One Codex thread's rollout, written as Codex writes it:
///     <c>sessions/YYYY/MM/DD/rollout-YYYY-MM-DDThh-mm-ss-&lt;thread id&gt;.jsonl</c> (local date), each line
///     <c>{"timestamp","type","payload"}</c> — <c>session_meta</c> first, <c>turn_context</c> with the model, and
///     <c>event_msg</c> lines: the user's message, <c>task_started</c> / <c>task_complete</c>, the agent's message and
///     <c>token_count</c> (the context and the rate limits). Created with the first prompt, as Codex does.
/// </summary>
public sealed class CodexRollout(CodexHome home, string threadId, string cwd, string version)
{
    public string ThreadId => threadId;

    public string? Path { get; private set; }

    public void AppendTurnStart(string model, string prompt)
    {
        EnsureCreated();
        Append("turn_context", new JsonObject
        {
            ["cwd"] = cwd, ["model"] = model, ["approval_policy"] = "on-request",
            ["sandbox_policy"] = new JsonObject { ["mode"] = "workspace-write" }
        });
        Append("event_msg", new JsonObject { ["type"] = "task_started", ["model_context_window"] = 258400 });
        Append("event_msg", new JsonObject { ["type"] = "user_message", ["message"] = prompt, ["images"] = new JsonArray() });
    }

    /// <summary>The reply, the context it leaves and the limits the backend sent, then the turn's end.</summary>
    public void AppendTurnEnd(string reply, long usedTokens, long contextWindow, JsonObject? rateLimits)
    {
        Append("event_msg", new JsonObject { ["type"] = "agent_message", ["message"] = reply });
        Append("event_msg", new JsonObject
        {
            ["type"] = "token_count",
            ["info"] = new JsonObject
            {
                ["total_token_usage"] = new JsonObject { ["total_tokens"] = usedTokens },
                ["last_token_usage"] = new JsonObject
                {
                    ["input_tokens"] = usedTokens - 20, ["output_tokens"] = 20, ["total_tokens"] = usedTokens
                },
                ["model_context_window"] = contextWindow
            },
            ["rate_limits"] = rateLimits?.DeepClone()
        });
        Append("event_msg", new JsonObject { ["type"] = "task_complete", ["last_agent_message"] = reply });
    }

    /// <summary>A thread name given with /rename: one line in session_index.jsonl.</summary>
    public void Rename(string name)
    {
        JsonLines.Append(home.SessionIndexFile, new JsonObject
        {
            ["id"] = threadId, ["thread_name"] = name, ["updated_at"] = DateTimeOffset.UtcNow.ToString("O")
        });
    }

    private void EnsureCreated()
    {
        if (Path is not null) return;

        var now = DateTime.Now;
        Path = System.IO.Path.Combine(home.SessionsDir, now.ToString("yyyy", CultureInfo.InvariantCulture),
            now.ToString("MM", CultureInfo.InvariantCulture), now.ToString("dd", CultureInfo.InvariantCulture),
            $"rollout-{now:yyyy-MM-ddTHH-mm-ss}-{threadId}.jsonl");
        Append("session_meta", new JsonObject
        {
            ["id"] = threadId,
            ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"),
            ["cwd"] = cwd,
            ["originator"] = "codex_cli_rs",
            ["cli_version"] = version,
            ["source"] = "cli",
            ["thread_source"] = "user",
            ["model_provider"] = "openai"
        });
    }

    private void Append(string type, JsonObject payload)
    {
        JsonLines.Append(Path!, new JsonObject
        {
            ["timestamp"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            ["type"] = type,
            ["payload"] = payload
        });
    }
}
