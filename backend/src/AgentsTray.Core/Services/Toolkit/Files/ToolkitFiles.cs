using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Toolkit.Helpers;
using AgentsTray.Core.Services.Toolkit.Models;
using AgentsTray.Domain.Toolkit;

namespace AgentsTray.Core.Services.Toolkit.Files;

/// <summary>
///     The toolkit's own files in <c>&lt;data&gt;/toolkit</c> (docs/shared-toolkit/PLAN.md, K1, K2): <c>state.json</c>
///     with the set's keys and the ledger, and a file per entry in <c>items/</c> with its form and its texts. A pass
///     writes the entries first and the state last, so a pass cut off midway leaves a state the next one completes.
/// </summary>
public sealed class ToolkitFiles(string root)
{
    public string Root => root;

    /// <summary>Whether the toolkit has a state: false before its first merge and after it was disabled.</summary>
    public bool Exists => File.Exists(StateFile);

    private string StateFile => Path.Combine(root, "state.json");

    private string ItemsFolder => Path.Combine(root, "items");

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private const int Version = 1;

    /// <summary>The state; <see cref="ToolkitState.Empty" /> when there is none.</summary>
    /// <exception cref="IOException">The state or an entry's file cannot be read or is not understood.</exception>
    public ToolkitState Load()
    {
        if (!Exists) return ToolkitState.Empty;

        try
        {
            var state = JsonNode.Parse(SharedFile.ReadAllText(StateFile)) as JsonObject
                        ?? throw new FormatException("The state is no JSON object.");
            var set = new Dictionary<ToolkitKey, ToolkitItem>();
            foreach (var (text, origin) in state["set"] as JsonObject ?? [])
            {
                var key = ToolkitKey.Parse(text);
                set[key] = LoadItem(key) with { Origin = origin?.GetValue<string>() ?? "" };
            }

            return new ToolkitState(set, LoadLedger(state["ledger"] as JsonObject ?? []));
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidOperationException
                                          or FileNotFoundException or DirectoryNotFoundException)
        {
            throw new IOException($"The shared toolkit's files in {root} are not understood: {error.Message}", error);
        }
    }

    /// <summary>Writes the entries that changed (a removed one's file goes), then the state.</summary>
    public void Save(ToolkitState state, IReadOnlyDictionary<ToolkitKey, ToolkitItem?> changed)
    {
        foreach (var (key, item) in changed)
            if (item is null) File.Delete(ItemFile(key));
            else SharedFile.WriteAllTextAtomic(ItemFile(key), ItemText(item));

        var set = new JsonObject();
        foreach (var (key, item) in state.Set.OrderBy(pair => pair.Key)) set[key.ToString()] = item.Origin;

        var ledger = new JsonObject();
        foreach (var (folder, marks) in state.Ledger.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var written = new JsonObject();
            foreach (var (key, mark) in marks.OrderBy(pair => pair.Key)) written[key.ToString()] = MarkJson(mark);
            ledger[folder] = written;
        }

        var json = new JsonObject { ["version"] = Version, ["set"] = set, ["ledger"] = ledger };
        SharedFile.WriteAllTextAtomic(StateFile, json.ToJsonString(Indented));
    }

    /// <summary>Forgets the set and the ledger (docs/shared-toolkit/PLAN.md, K9); the folders keep what they hold.</summary>
    public void Delete()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    private ToolkitItem LoadItem(ToolkitKey key)
    {
        var json = JsonNode.Parse(SharedFile.ReadAllText(ItemFile(key))) as JsonObject
                   ?? throw new FormatException($"The entry {key} is no JSON object.");
        var item = ItemJson.Read(json["item"] as JsonObject ?? throw new FormatException($"The entry {key} has no item."));
        var natives = (json["natives"] as JsonObject ?? [])
            .ToDictionary(pair => pair.Key, pair => pair.Value?.GetValue<string>() ?? "", StringComparer.Ordinal);
        return new ToolkitItem(key, item, ToolkitHashes.Neutral(item)) { Natives = natives };
    }

    private static Dictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>> LoadLedger(JsonObject json)
    {
        var ledger = new Dictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>>(StringComparer.Ordinal);
        foreach (var (folder, node) in json)
        {
            var marks = new Dictionary<ToolkitKey, LedgerMark>();
            foreach (var (key, mark) in node as JsonObject ?? [])
                if (mark is JsonObject fields)
                    marks[ToolkitKey.Parse(key)] = new LedgerMark(Text(fields, "hash"), Text(fields, "base"))
                    {
                        NotHere = Enum.TryParse<NotHereReason>(Text(fields, "notHere"), true, out var reason)
                            ? reason
                            : null
                    };

            ledger[folder] = marks;
        }

        return ledger;
    }

    private static JsonObject MarkJson(LedgerMark mark)
    {
        var json = new JsonObject();
        if (mark.Hash is not null) json["hash"] = mark.Hash;
        if (mark.Base is not null) json["base"] = mark.Base;
        if (mark.NotHere is { } reason) json["notHere"] = JsonNamingPolicy.CamelCase.ConvertName(reason.ToString());
        return json;
    }

    private static string ItemText(ToolkitItem item)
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

    private static string? Text(JsonObject json, string key)
    {
        return json[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    /// <summary>An entry's file is named by its key's hash: a name may hold any character.</summary>
    private string ItemFile(ToolkitKey key)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key.ToString())));
        return Path.Combine(ItemsFolder, hash[..24] + ".json");
    }
}
