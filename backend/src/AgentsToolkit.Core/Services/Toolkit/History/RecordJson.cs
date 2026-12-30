using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.History;

/// <summary>A record of the history and the journal's head as their files hold them (docs/toolkit-history/PLAN.md, T1, T2).</summary>
internal static class RecordJson
{
    public const int Version = 1;

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Write(HistoryRecord record)
    {
        var entries = new JsonArray();
        foreach (var entry in record.Entries)
        {
            var json = new JsonObject { ["key"] = entry.Key.ToString(), ["change"] = Code(entry.Change) };
            if (entry.Before is not null) json["before"] = entry.Before;
            if (entry.After is not null) json["after"] = entry.After;
            if (entry.Origins.Count > 0) json["origins"] = new JsonArray(entry.Origins.Select(id => (JsonNode)id).ToArray());
            entries.Add(json);
        }

        var folders = new JsonObject();
        foreach (var (id, label) in record.Folders.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var json = new JsonObject { ["subscription"] = label.Subscription };
            if (label.Machine is not null) json["machine"] = label.Machine;
            folders[id] = json;
        }

        return new JsonObject
        {
            ["version"] = Version,
            ["id"] = record.Id,
            ["time"] = record.Time.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            ["cause"] = Code(record.Cause),
            ["entries"] = entries,
            ["folders"] = folders
        }.ToJsonString(Indented);
    }

    /// <exception cref="FormatException">The text is no record this writes.</exception>
    public static HistoryRecord Read(string text)
    {
        try
        {
            var json = JsonNode.Parse(text) as JsonObject ?? throw new FormatException("The record is no JSON object.");
            var entries = (json["entries"] as JsonArray ?? []).OfType<JsonObject>().Select(entry =>
                new HistoryEntry(ToolkitKey.Parse(Text(entry, "key")), Parse<ToolkitHistoryChange>(Text(entry, "change")),
                    Optional(entry, "before"), Optional(entry, "after"))
                {
                    Origins = (entry["origins"] as JsonArray ?? []).Select(id => id?.GetValue<string>() ?? "")
                        .Where(id => id.Length > 0).ToList()
                }).ToList();
            var folders = (json["folders"] as JsonObject ?? []).ToDictionary(pair => pair.Key,
                pair => pair.Value is JsonObject label
                    ? new FolderLabel(Text(label, "subscription"), Optional(label, "machine"))
                    : throw new FormatException($"The folder {pair.Key} has no names."), StringComparer.Ordinal);
            var time = DateTimeOffset.Parse(Text(json, "time"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            return new HistoryRecord(Text(json, "id"), time, Parse<ToolkitHistoryCause>(Text(json, "cause")), entries)
            {
                Folders = folders
            };
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new FormatException(error.Message, error);
        }
    }

    /// <summary>The head: the newest record's id and each key's value hash after it.</summary>
    public static string WriteHead(string? last, IReadOnlyDictionary<ToolkitKey, string> values)
    {
        var map = new JsonObject();
        foreach (var (key, hash) in values.OrderBy(pair => pair.Key)) map[key.ToString()] = hash;

        var json = new JsonObject { ["version"] = Version, ["values"] = map };
        if (last is not null) json["last"] = last;
        return json.ToJsonString(Indented);
    }

    /// <exception cref="FormatException">The text is no head this writes.</exception>
    public static (string? Last, Dictionary<ToolkitKey, string> Values) ReadHead(string text)
    {
        try
        {
            var json = JsonNode.Parse(text) as JsonObject ?? throw new FormatException("The head is no JSON object.");
            var values = (json["values"] as JsonObject ?? []).ToDictionary(pair => ToolkitKey.Parse(pair.Key),
                pair => pair.Value?.GetValue<string>() ?? throw new FormatException($"{pair.Key} has no value."));
            return (Optional(json, "last"), values);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new FormatException(error.Message, error);
        }
    }

    private static string Code<T>(T value) where T : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }

    private static T Parse<T>(string text) where T : struct, Enum
    {
        return Enum.TryParse<T>(text, true, out var value) && Enum.IsDefined(value)
            ? value
            : throw new FormatException($"'{text}' is no {typeof(T).Name}.");
    }

    private static string Text(JsonObject json, string key)
    {
        return Optional(json, key) ?? throw new FormatException($"'{key}' is missing.");
    }

    private static string? Optional(JsonObject json, string key)
    {
        return json[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
