using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Stores;

/// <summary>
///     An agent's MCP servers kept in the <c>mcpServers</c> map of a JSON file (Claude Code's <c>.claude.json</c>, which
///     sits beside its main folder and inside any other; Antigravity's <c>config/mcp_config.json</c>). Only the entry
///     written changes: the rest of the file stays (an account, trusted folders), written back indented by two spaces.
/// </summary>
/// <param name="fileOf">The file's place for a folder.</param>
public sealed class JsonServersStore(Func<string, string> fileOf, IServerJsonFormat format)
    : PortableStore<PortableServer>(ToolkitKind.Servers)
{
    public override string NativeFormat => format.Name;

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private const string Key = "mcpServers";

    public override IReadOnlyList<PortableServer> ReadItems(string home)
    {
        if (Servers(home) is not { } servers) return [];

        var items = new List<PortableServer>();
        foreach (var (name, node) in servers)
            if (node is JsonObject entry && format.Parse(name, entry) is { } server)
                items.Add(server with { Native = new PortableNative(format.Name, entry.ToJsonString()) });

        return items;
    }

    public override bool Has(string home, string name)
    {
        return Servers(home)?[name] is not null;
    }

    public override bool HoldsItem(string home, PortableServer item)
    {
        return Servers(home)?[item.Name] is { } existing && existing.ToJsonString() == EntryOf(item).ToJsonString();
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        if (Servers(home)?[name] is not { } existing) return;

        var copy = Path.Combine(backupFolder,
            $"{Path.GetFileName(fileOf(home))}.{Key}.{PortableNames.FileName(name)}.json");
        Directory.CreateDirectory(backupFolder);
        File.WriteAllText(copy, existing.ToJsonString(Indented));
    }

    public override void WriteItem(string home, PortableServer item)
    {
        var root = Root(home) ?? [];
        if (root[Key] is not JsonObject servers)
        {
            servers = [];
            root[Key] = servers;
        }

        servers[item.Name] = EntryOf(item);
        SharedFile.WriteAllTextAtomic(fileOf(home), root.ToJsonString(Indented));
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [fileOf(home)];
    }

    public override void Remove(string home, string name)
    {
        if (Root(home) is not { } root || root[Key] is not JsonObject servers || !servers.Remove(name)) return;

        SharedFile.WriteAllTextAtomic(fileOf(home), root.ToJsonString(Indented));
    }

    protected override IReadOnlyList<ToolkitNote> NotesFor(PortableServer item)
    {
        if (item.NativeIn(format.Name) is not null) return [];
        if (!format.Takes(item.Kind)) return [new ToolkitNote(ToolkitNoteKind.Unsupported)];

        return item.Extras.Count > 0
            ? [new ToolkitNote(ToolkitNoteKind.AgentOnlyFields, string.Join(", ", item.Extras))]
            : [];
    }

    /// <summary>The server's own entry where it came from this format, so nothing of it is lost; else composed.</summary>
    private JsonNode EntryOf(PortableServer item)
    {
        return item.NativeIn(format.Name) is { } native ? JsonNode.Parse(native)! : format.Compose(item);
    }

    private JsonObject? Servers(string home)
    {
        return Root(home)?[Key] as JsonObject;
    }

    /// <summary>The file's object; null when it is not there or empty (as Antigravity leaves its file).</summary>
    /// <exception cref="IOException">It is there but not a JSON object.</exception>
    private JsonObject? Root(string home)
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
