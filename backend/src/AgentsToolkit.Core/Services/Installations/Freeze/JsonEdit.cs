using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>JSON settings edited as a tree, written indented with the characters as they are.</summary>
internal static class JsonEdit
{
    private static readonly JsonSerializerOptions Options = new()
        { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static JsonObject Object(string? json, string fileName)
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

    public static string Write(JsonObject root)
    {
        return root.ToJsonString(Options);
    }
}