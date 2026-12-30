using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     One top-level value of a JSON file (Claude's <c>mcpServers</c> in .claude.json), whatever else the file holds: the
///     rest stays as it is (an account, trusted folders). The file's place in a folder is <paramref name="fileOf" />'s
///     (Claude's main .claude.json sits beside its folder). The file is written back indented by two spaces, as Claude
///     Code writes it.
/// </summary>
/// <param name="parts">What of the value each folder keeps as it has it; a value that holds nothing else counts as missing.</param>
public sealed class JsonKeySyncItem(SeedItem seed, string key, Func<string, string> fileOf, IFileParts parts)
    : SyncItem(seed)
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public override IReadOnlyList<string> Entries(string home)
    {
        return ReadRoot(home)?[key] is { } value && parts.Without(value.ToJsonString()).Length > 0 ? [""] : [];
    }

    public override byte[] Read(string home, string entry)
    {
        var value = ReadRoot(home)?[key] ?? throw new IOException($"{fileOf(home)} has no {key}.");
        return Encoding.UTF8.GetBytes(parts.Without(value.ToJsonString()));
    }

    public override bool IsSame(byte[] contents, byte[] other)
    {
        return parts.Same(Encoding.UTF8.GetString(contents), Encoding.UTF8.GetString(other));
    }

    public override void Write(string home, string entry, byte[] contents)
    {
        var root = ReadRoot(home) ?? new JsonObject();
        root[key] = JsonNode.Parse(parts.With(Encoding.UTF8.GetString(contents), root[key]?.ToJsonString()));
        SharedFile.WriteAllTextAtomic(fileOf(home), root.ToJsonString(Indented));
    }

    public override void Delete(string home, string entry)
    {
        if (ReadRoot(home) is not { } root || root[key] is not { } value) return;

        var kept = parts.With("", value.ToJsonString());
        if (kept.Length > 0) root[key] = JsonNode.Parse(kept);
        else root.Remove(key);
        SharedFile.WriteAllTextAtomic(fileOf(home), root.ToJsonString(Indented));
    }

    public override string DisplayPath(string entry)
    {
        return $"{Seed.RelativePath.Replace('\\', '/')} › {key}";
    }

    public override string BackupPath(string entry)
    {
        return $"{Path.GetFileName(Seed.RelativePath)}.{key}.json";
    }

    /// <summary>The file's object; null when it is not there.</summary>
    /// <exception cref="IOException">It is there but not a JSON object.</exception>
    private JsonObject? ReadRoot(string home)
    {
        var file = fileOf(home);
        if (!File.Exists(file)) return null;

        var text = SharedFile.ReadAllText(file);
        if (string.IsNullOrWhiteSpace(text)) return null;

        try
        {
            return JsonNode.Parse(text) as JsonObject ?? throw new IOException($"{file} is not a JSON object.");
        }
        catch (JsonException error)
        {
            throw new IOException($"{file} is not valid JSON: {error.Message}", error);
        }
    }
}
