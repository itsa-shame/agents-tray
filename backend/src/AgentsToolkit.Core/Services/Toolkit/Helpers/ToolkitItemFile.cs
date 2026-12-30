using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     An entry of the set as one JSON text: its key, its form (<see cref="ItemJson" />) and its own texts by format, in
///     a fixed order, so one value always gives the same text. The set's <c>items/</c> and the history's values keep
///     entries so (docs/shared-toolkit/PLAN.md, K1; docs/toolkit-history/PLAN.md, T1). The origin is not part of it.
/// </summary>
public static class ToolkitItemFile
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Write(ToolkitItem item)
    {
        var natives = new JsonObject();
        foreach (var (format, text) in item.Natives.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            natives[format] = text;

        var json = new JsonObject
        {
            ["key"] = item.Key.ToString(), ["item"] = ItemJson.Write(item.Item), ["natives"] = natives
        };
        return json.ToJsonString(Indented);
    }

    /// <exception cref="FormatException">The text is no entry this writes.</exception>
    /// <exception cref="JsonException">The text is no JSON.</exception>
    /// <exception cref="InvalidOperationException">A field has another JSON type.</exception>
    public static ToolkitItem Read(string text)
    {
        var json = JsonNode.Parse(text) as JsonObject ?? throw new FormatException("The entry is no JSON object.");
        var key = ToolkitKey.Parse(json["key"]?.GetValue<string>() ?? throw new FormatException("The entry has no key."));
        var item = ItemJson.Read(json["item"] as JsonObject ?? throw new FormatException($"The entry {key} has no item."));
        var natives = (json["natives"] as JsonObject ?? [])
            .ToDictionary(pair => pair.Key, pair => pair.Value?.GetValue<string>() ?? "", StringComparer.Ordinal);
        return new ToolkitItem(key, item, ToolkitHashes.Neutral(item)) { Natives = natives };
    }
}
