using AgentsToolkit.Core.Services.Subscriptions.Sync;

namespace AgentsToolkit.Core.Services.Toolkit.Codex;

/// <summary>The <c>[mcp_servers.*]</c> tables of a Codex <c>config.toml</c>: the shared toolkit's part of the file.</summary>
public sealed class CodexServerParts : IFileParts
{
    public string Without(string text)
    {
        var result = text;
        foreach (var name in new CodexServerTables(text).Names) result = new CodexServerTables(result).With(name, []);
        return result;
    }

    public string With(string text, string? kept)
    {
        var result = Without(text);
        if (kept is null) return result;

        var own = new CodexServerTables(kept);
        foreach (var name in own.Names) result = new CodexServerTables(result).With(name, own.LinesOf(name));
        return result;
    }
}
