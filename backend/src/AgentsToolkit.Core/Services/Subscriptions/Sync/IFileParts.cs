namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     The parts of a file another feature keeps in it (the shared toolkit's MCP servers in Codex's config.toml, its
///     rules block in Codex's AGENTS.md, the tray's own MCP server with its token): a copy of the file between two
///     folders leaves them as the target has them.
/// </summary>
public interface IFileParts
{
    /// <summary>The text without the parts.</summary>
    string Without(string text);

    /// <summary>The text with the parts <paramref name="kept" /> has (none when it is null) in place of its own.</summary>
    string With(string text, string? kept);

    /// <summary>Whether two texts without the parts say the same.</summary>
    bool Same(string text, string other)
    {
        return text == other;
    }
}
