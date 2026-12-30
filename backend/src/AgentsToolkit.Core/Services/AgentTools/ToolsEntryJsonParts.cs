using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Subscriptions.Sync;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     The tray's own MCP server in an agent's JSON (docs/mcp-tokens/PLAN.md): its entry holds the token of that very
///     subscription, so no copy between folders carries it. A text without the entry stays as it is, to the byte; one
///     that is not JSON has none.
/// </summary>
/// <param name="key">The property the map of servers stands in; null: the text is the map itself.</param>
public sealed class ToolsEntryJsonParts(string? key) : IFileParts
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Without(string text)
    {
        if (Parse(text) is not { } root || Own(root) is null) return text;

        var servers = Servers(root)!;
        servers.Remove(ToolsServer.Name);
        if (key is not null && servers.Count == 0) root.Remove(key);
        return root.Count == 0 ? "" : root.ToJsonString(Indented);
    }

    public string With(string text, string? kept)
    {
        var without = Without(text);
        if (kept is null || Own(Parse(kept)) is not { } own) return without;
        if ((without.Length == 0 ? new JsonObject() : Parse(without)) is not { } root) return without;

        if (key is not null && root[key] is not JsonObject) root[key] = new JsonObject();
        Servers(root)![ToolsServer.Name] = own.DeepClone();
        return root.ToJsonString(Indented);
    }

    /// <summary>By what they hold: taking the entry out of one of them has laid it out anew.</summary>
    public bool Same(string text, string other)
    {
        return text == other || (Parse(text) is { } root && JsonNode.DeepEquals(root, Parse(other)));
    }

    private JsonObject? Servers(JsonObject root)
    {
        return key is null ? root : root[key] as JsonObject;
    }

    /// <summary>The tray's entry; null when there is none or the name is taken by one of the user's own.</summary>
    private JsonNode? Own(JsonObject? root)
    {
        return root is not null && Servers(root)?[ToolsServer.Name] is JsonObject entry &&
               ToolsServer.IsOwn(MemoryJson.Text(entry["command"]))
            ? entry
            : null;
    }

    private static JsonObject? Parse(string text)
    {
        try
        {
            return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
