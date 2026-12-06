using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Core.IO;

namespace AgentsTray.Sandbox.Storage.Keys;

/// <summary>
///     The sandbox machine's secret store, which the Keychain (<c>security</c>) and Secret Service (<c>secret-tool</c>)
///     stand-ins share: one JSON file (<see cref="FileName" /> next to the sandbox file) mapping an item's key — its
///     attributes, sorted — to its secret, so a test can see what the app stored.
/// </summary>
public sealed class KeyRing(string file)
{
    public string File { get; } = file;

    public const string FileName = "keyring.json";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>The item's key: its attributes as <c>name=value</c>, sorted by name, joined with <c>;</c>.</summary>
    public static string KeyOf(IEnumerable<KeyValuePair<string, string>> attributes)
    {
        return string.Join(';', attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{pair.Key}={pair.Value}"));
    }

    public string? Find(string key)
    {
        return Load()[key]?.GetValue<string>();
    }

    public void Store(string key, string secret)
    {
        var items = Load();
        items[key] = secret;
        SharedFile.WriteAllTextAtomic(File, items.ToJsonString(Indented));
    }

    public bool Remove(string key)
    {
        var items = Load();
        if (!items.Remove(key)) return false;

        SharedFile.WriteAllTextAtomic(File, items.ToJsonString(Indented));
        return true;
    }

    private JsonObject Load()
    {
        try
        {
            return System.IO.File.Exists(File) ? JsonNode.Parse(System.IO.File.ReadAllText(File)) as JsonObject ?? [] : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
