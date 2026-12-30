using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     An agent's JSON file changed for the shared memory: read as an object (an empty file is an empty object, as the
///     Antigravity CLI leaves its MCP file), changed, and written back only when its content differs, so a file the
///     entries leave alone keeps its bytes.
/// </summary>
internal static class MemoryJson
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>The text after <paramref name="change" />; the text as it was (null for no file) when nothing changed.</summary>
    /// <exception cref="FormatException">The file is not a JSON object; it is left as it is.</exception>
    public static string? Edit(string? json, string fileName, Action<JsonObject> change)
    {
        var root = Parse(json, fileName);
        var before = root.ToJsonString();
        change(root);
        return root.ToJsonString() == before ? json : root.ToJsonString(WriteOptions);
    }

    public static JsonObject Parse(string? json, string fileName)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? throw new FormatException($"{fileName} is not a JSON object.");
        }
        catch (JsonException error)
        {
            throw new FormatException($"{fileName} is not valid JSON.", error);
        }
    }

    public static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    public static JsonArray Strings(IEnumerable<string> values)
    {
        return new JsonArray(values.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());
    }
}
