using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Agents.Models;

/// <summary>An agent's output of one JSON object a line, among other lines (warnings, notices), which are skipped.</summary>
internal static class JsonLines
{
    public static IReadOnlyList<JsonObject> Read(string output)
    {
        return output.Split('\n').Select(Parse).OfType<JsonObject>().ToList();
    }

    public static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    private static JsonObject? Parse(string line)
    {
        if (!line.TrimStart().StartsWith('{')) return null;

        try
        {
            return JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
