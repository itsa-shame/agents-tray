using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Codex;

/// <summary>
///     Codex's MCP servers: the <c>[mcp_servers.*]</c> tables of its <c>config.toml</c>
///     (<see cref="CodexServerTables" />). Codex reaches a server as a program or over Streamable HTTP; the older SSE
///     transport it has not.
/// </summary>
public sealed class CodexServersStore : PortableStore<PortableServer>
{
    public override string NativeFormat => CodexServerTables.Format;

    public const string FileName = "config.toml";

    public CodexServersStore() : base(ToolkitKind.Servers)
    {
    }

    public override IReadOnlyList<PortableServer> ReadItems(string home)
    {
        var tables = Tables(home);
        return tables.Names.Select(name =>
            {
                try
                {
                    return tables.Server(name);
                }
                catch (FormatException error)
                {
                    throw new IOException(
                        $"{FileIn(home)}: the MCP server '{name}' is not understood. {error.Message}", error);
                }
            })
            .ToList();
    }

    public override bool Has(string home, string name)
    {
        return Tables(home).LinesOf(name).Count > 0;
    }

    public override bool HoldsItem(string home, PortableServer item)
    {
        return Tables(home).LinesOf(item.Name).SequenceEqual(LinesOf(item));
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        var lines = Tables(home).LinesOf(name);
        if (lines.Count == 0) return;

        Directory.CreateDirectory(backupFolder);
        File.WriteAllText(Path.Combine(backupFolder, $"{FileName}.mcp_servers.{PortableNames.FileName(name)}.toml"),
            string.Join('\n', lines) + "\n");
    }

    public override void WriteItem(string home, PortableServer item)
    {
        SharedFile.WriteAllTextAtomic(FileIn(home), Tables(home).With(item.Name, LinesOf(item)));
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [FileIn(home)];
    }

    public override void Remove(string home, string name)
    {
        var tables = Tables(home);
        if (tables.LinesOf(name).Count == 0) return;

        SharedFile.WriteAllTextAtomic(FileIn(home), tables.With(name, []));
    }

    protected override IReadOnlyList<ToolkitNote> NotesFor(PortableServer item)
    {
        if (item.NativeIn(CodexServerTables.Format) is not null) return [];
        if (item.Kind == PortableServerKind.Sse) return [new ToolkitNote(ToolkitNoteKind.Unsupported)];

        return item.Extras.Count > 0
            ? [new ToolkitNote(ToolkitNoteKind.AgentOnlyFields, string.Join(", ", item.Extras))]
            : [];
    }

    /// <summary>The server's own tables where it came from a Codex folder, so nothing of it is lost; else composed.</summary>
    private static IReadOnlyList<string> LinesOf(PortableServer item)
    {
        return item.NativeIn(CodexServerTables.Format) is { } native
            ? native.Split('\n')
            : CodexServerTables.Compose(item);
    }

    private static string FileIn(string home)
    {
        return Path.Combine(home, FileName);
    }

    private static CodexServerTables Tables(string home)
    {
        var file = FileIn(home);
        return new CodexServerTables(File.Exists(file) ? SharedFile.ReadAllText(file) : null);
    }
}
