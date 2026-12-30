using AgentsToolkit.Core.Services.Subscriptions.Sync;
using AgentsToolkit.Core.Services.Toolkit.Codex;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>The tray's own MCP server in a Codex <c>config.toml</c>, left out of a copy as <see cref="ToolsEntryJsonParts" /> does.</summary>
public sealed class ToolsEntryCodexParts : IFileParts
{
    public string Without(string text)
    {
        var tables = new CodexServerTables(text);
        return IsOwn(tables) ? tables.With(ToolsServer.Name, []) : text;
    }

    public string With(string text, string? kept)
    {
        var without = Without(text);
        if (kept is null) return without;

        var tables = new CodexServerTables(kept);
        return IsOwn(tables)
            ? new CodexServerTables(without).With(ToolsServer.Name, tables.LinesOf(ToolsServer.Name))
            : without;
    }

    private static bool IsOwn(CodexServerTables tables)
    {
        return tables.Names.Contains(ToolsServer.Name, StringComparer.Ordinal) &&
               tables.LinesOf(ToolsServer.Name).Any(ToolsServer.IsOwn);
    }
}
