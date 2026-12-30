using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Claude.Models;

namespace AgentsToolkit.Sandbox.Storage.Claude;

/// <summary>
///     The files of one emulated Claude Code session, written as Claude Code writes them: the session file
///     (<c>sessions/&lt;pid&gt;.json</c>: pid, start, folder, idle / busy), the transcript
///     (<c>projects/&lt;folder&gt;/&lt;session&gt;.jsonl</c>: user and assistant lines with usage, the title, the last
///     prompt) and the prompt history.
/// </summary>
public sealed class ClaudeSessionFiles(ClaudeHome home, string sessionId, string cwd, string version)
{
    public string SessionId => sessionId;

    public string Cwd => cwd;

    public string TranscriptPath => home.TranscriptFile(cwd, sessionId);

    public int Pid { get; } = Environment.ProcessId;

    public long StartedAt { get; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>The process's creation time as a FILETIME, which Claude Code records on Windows.</summary>
    public long? ProcStart { get; } = Host.Current == HostOs.Windows
        ? Process.GetCurrentProcess().StartTime.ToFileTimeUtc()
        : null;

    /// <summary>The context's tokens as Claude reports them: a little fresh input, the rest written to or read from the cache.</summary>
    public static JsonObject Usage(long usedTokens)
    {
        var fresh = Math.Min(usedTokens, 3);
        var created = (usedTokens - fresh) / 10;
        return new JsonObject
        {
            ["input_tokens"] = fresh,
            ["cache_creation_input_tokens"] = created,
            ["cache_read_input_tokens"] = usedTokens - fresh - created,
            ["output_tokens"] = 12
        };
    }

    public void WriteSessionFile(ClaudeState state)
    {
        var file = new JsonObject
        {
            ["pid"] = Pid,
            ["sessionId"] = sessionId,
            ["cwd"] = cwd,
            ["startedAt"] = StartedAt,
            ["kind"] = "interactive",
            ["entrypoint"] = "cli",
            ["status"] = state.Status
        };
        if (ProcStart is { } procStart) file["procStart"] = procStart.ToString();
        if (state.Name is { } name)
        {
            file["name"] = name;
            file["nameSource"] = "user";
        }

        SharedFile.WriteAllTextAtomic(home.SessionFile(Pid), file.ToJsonString());
    }

    /// <summary>Removes the session file; one a reader holds stays (the app's probe sees the process gone anyway).</summary>
    public void RemoveSessionFile()
    {
        SharedFile.TryDelete(home.SessionFile(Pid));
    }

    /// <summary>A typed prompt: the user line, the last prompt and the history entry. Returns the line's uuid.</summary>
    public string AppendPrompt(string text, string? parentUuid)
    {
        var uuid = Guid.NewGuid().ToString();
        AppendEntry(new JsonObject
        {
            ["parentUuid"] = parentUuid,
            ["isSidechain"] = false,
            ["userType"] = "external",
            ["type"] = "user",
            ["message"] = new JsonObject { ["role"] = "user", ["content"] = text },
            ["uuid"] = uuid
        });
        AppendEntry(new JsonObject { ["type"] = "last-prompt", ["lastPrompt"] = text });
        JsonLines.Append(home.HistoryFile, new JsonObject
        {
            ["display"] = text,
            ["pastedContents"] = new JsonObject(),
            ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ["project"] = cwd
        });
        return uuid;
    }

    /// <summary>The reply, with the usage that puts <paramref name="usedTokens" /> in the context. Returns its uuid.</summary>
    public string AppendReply(string text, string model, long usedTokens, string parentUuid)
    {
        var uuid = Guid.NewGuid().ToString();
        AppendEntry(new JsonObject
        {
            ["parentUuid"] = parentUuid,
            ["isSidechain"] = false,
            ["type"] = "assistant",
            ["message"] = new JsonObject
            {
                ["id"] = "msg_" + Guid.NewGuid().ToString("N")[..24],
                ["type"] = "message",
                ["role"] = "assistant",
                ["model"] = model,
                ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
                ["usage"] = Usage(usedTokens)
            },
            ["uuid"] = uuid
        });
        return uuid;
    }

    public void AppendTitle(string title)
    {
        AppendEntry(new JsonObject { ["type"] = "ai-title", ["aiTitle"] = title });
    }

    private void AppendEntry(JsonObject entry)
    {
        entry["cwd"] = cwd;
        entry["sessionId"] = sessionId;
        entry["version"] = version;
        entry["timestamp"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        JsonLines.Append(TranscriptPath, entry);
    }
}
