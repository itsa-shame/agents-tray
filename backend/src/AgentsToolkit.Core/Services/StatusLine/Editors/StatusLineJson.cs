using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Services.StatusLine.Editors;

/// <summary>The <c>statusLine</c> block of a JSON settings file: added only when free or already the app's own.</summary>
internal static class StatusLineJson
{
    private const string Key = "statusLine";
    /// <summary>The CLI's names, now and until 0.13.0: an older version's command is replaced.</summary>
    private static readonly string[] OwnMarkers = ["agents-toolkit-cli", "agents-tray-cli"];

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static (string Json, StatusLineOutcome Outcome) With(string? existingJson, string command, JsonObject block,
        string fileName)
    {
        var root = ParseObject(existingJson, fileName);
        if (root[Key] is { } current)
        {
            var currentCommand = CommandOf(current);
            if (currentCommand == command) return (existingJson!, StatusLineOutcome.AlreadySet);

            if (currentCommand is null || 
                !OwnMarkers.Any(marker => currentCommand.Contains(marker, StringComparison.OrdinalIgnoreCase)))
                return (existingJson!, StatusLineOutcome.Conflict);
        }

        root[Key] = block;
        return (root.ToJsonString(WriteOptions), StatusLineOutcome.Added);
    }

    public static (string Json, bool Removed) Without(string existingJson, string command, string fileName)
    {
        var root = ParseObject(existingJson, fileName);
        if (root[Key] is not { } current || CommandOf(current) != command) return (existingJson, false);

        root.Remove(Key);
        return (root.ToJsonString(WriteOptions), true);
    }

    private static string? CommandOf(JsonNode node)
    {
        return node is JsonObject obj && obj["command"] is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : null;
    }

    private static JsonObject ParseObject(string? json, string fileName)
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
}