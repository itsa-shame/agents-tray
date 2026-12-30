using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     Finds the versions an agent's calls made in the messages between it and the store's MCP bridge (JSON-RPC, a
///     message per line): a call of a tool that writes pages is remembered by its id, and its answer names the versions:
///     <c>page_id</c> at the answer's top, or one per entry of <c>pages</c>. Nothing is changed, and a line that does not
///     read is nobody's.
/// </summary>
public sealed class MemoryWriteWatch
{
    /// <summary>The store's tools whose answer names versions they wrote (ai-memory 3.7.5).</summary>
    private static readonly string[] WritingTools =
        ["memory_write_page", "memory_patch_page", "memory_write_pages_batch", "memory_restore_page"];

    private readonly Lock _gate = new();
    private readonly HashSet<string> _waiting = new(StringComparer.Ordinal);

    /// <summary>A line from the agent.</summary>
    public void Asked(string line)
    {
        // Most messages are none of these calls: they are not parsed.
        if (!WritingTools.Any(tool => line.Contains(tool, StringComparison.Ordinal))) return;

        foreach (var message in Messages(line))
            if (Text(message["method"]) == "tools/call" && message["params"] is JsonObject call &&
                WritingTools.Contains(Text(call["name"])) && message["id"] is { } id)
                lock (_gate)
                {
                    _waiting.Add(id.ToJsonString());
                }
    }

    /// <summary>A line from the store; the ids of the versions it says were written.</summary>
    public IReadOnlyList<string> Answered(string line)
    {
        lock (_gate)
        {
            if (_waiting.Count == 0) return [];
        }

        var versions = new List<string>();
        foreach (var message in Messages(line))
        {
            if (message["id"] is not { } id || message["method"] is not null) continue;

            lock (_gate)
            {
                if (!_waiting.Remove(id.ToJsonString())) continue;
            }

            versions.AddRange(Versions(message["result"] as JsonObject));
        }

        return versions;
    }

    private static IEnumerable<string> Versions(JsonObject? result)
    {
        if (result?["content"] is not JsonArray content) yield break;

        foreach (var text in content.OfType<JsonObject>().Select(part => Text(part["text"])).OfType<string>())
        {
            if (Parse(text) is not JsonObject answer) continue;

            if (Text(answer["page_id"]) is { Length: > 0 } version) yield return version;

            if (answer["pages"] is not JsonArray pages) continue;

            foreach (var page in pages.OfType<JsonObject>())
                if (Text(page["page_id"]) is { Length: > 0 } written)
                    yield return written;
        }
    }

    /// <summary>The line's messages: one, or a batch's.</summary>
    private static IEnumerable<JsonObject> Messages(string line)
    {
        return Parse(line) switch
        {
            JsonObject message => [message],
            JsonArray batch => batch.OfType<JsonObject>(),
            _ => []
        };
    }

    private static JsonNode? Parse(string text)
    {
        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
