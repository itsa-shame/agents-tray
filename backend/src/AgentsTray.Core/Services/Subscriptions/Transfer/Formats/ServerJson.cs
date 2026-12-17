using System.Text.Json.Nodes;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>The parts of an MCP server's JSON entry the agents share: strings, lists of strings, maps of strings.</summary>
internal static class ServerJson
{
    public static string Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : "";
    }

    public static IReadOnlyList<string> Texts(JsonNode? node)
    {
        return node is JsonArray array ? array.Select(Text).ToList() : [];
    }

    /// <summary>A map's string values, in the file's order; a value that is not a string is left out.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Map(JsonNode? node)
    {
        return node is JsonObject map
            ? map.Where(pair => pair.Value is JsonValue value && value.TryGetValue<string>(out _))
                .Select(pair => KeyValuePair.Create(pair.Key, Text(pair.Value)))
                .ToList()
            : [];
    }

    public static JsonArray Array(IEnumerable<string> values)
    {
        return new JsonArray(values.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());
    }

    public static JsonObject Object(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        var map = new JsonObject();
        foreach (var (key, value) in pairs) map[key] = value;
        return map;
    }

    /// <summary>The entry's keys that are none of <paramref name="carried" />.</summary>
    public static IReadOnlyList<string> Extras(JsonObject entry, params string[] carried)
    {
        return entry.Select(pair => pair.Key).Where(key => !carried.Contains(key)).ToList();
    }
}
