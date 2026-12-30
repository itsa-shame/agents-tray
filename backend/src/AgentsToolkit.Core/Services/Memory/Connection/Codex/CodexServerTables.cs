namespace AgentsToolkit.Core.Services.Memory.Connection.Codex;

/// <summary>
///     One MCP server of the tray's in a Codex <c>config.toml</c>: its table and the tables below it, edited as whole
///     tables, line by line, so every other line of the file stays as it was.
/// </summary>
internal static class CodexServerTables
{
    public static string TableOf(string server)
    {
        return "mcp_servers." + server;
    }

    /// <summary>The text with <paramref name="wanted" /> as the server's tables (none: without them); as it was when nothing changes.</summary>
    /// <param name="isOwn">Whether a line of the tables there now is the tray's.</param>
    /// <param name="foreign">The name is taken by a table that is not the tray's: the text is left as it is.</param>
    public static string? With(string? toml, string server, Func<string, bool> isOwn, IReadOnlyList<string> wanted,
        out bool foreign)
    {
        var text = toml ?? "";
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        var own = OwnLines(lines, server);
        var current = own.Select(index => lines[index]).ToList();
        foreign = current.Count > 0 && !current.Exists(line => isOwn(line) || isOwn(line.Replace(@"\\", @"\")));
        if (foreign) return toml;

        if (Trimmed(current).SequenceEqual(wanted)) return toml;

        var kept = lines.Where((_, index) => !own.Contains(index)).ToList();
        while (kept.Count > 0 && kept[^1].Length == 0) kept.RemoveAt(kept.Count - 1);
        if (wanted.Count > 0)
        {
            if (kept.Count > 0) kept.Add("");
            kept.AddRange(wanted);
        }

        return kept.Count == 0 ? "" : string.Join(newline, kept) + newline;
    }

    /// <summary>A TOML string: literal (single quotes, nothing escaped) unless the value has a single quote.</summary>
    public static string Text(string value)
    {
        return value.Contains('\'')
            ? "\"" + value.Replace(@"\", @"\\").Replace("\"", "\\\"") + "\""
            : "'" + value + "'";
    }

    /// <summary>The indexes of the lines of the server's tables: each header and what follows it up to the next header.</summary>
    private static HashSet<int> OwnLines(List<string> lines, string server)
    {
        var own = new HashSet<int>();
        var inside = false;
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index].Trim();
            if (line.StartsWith('[')) inside = IsHeaderOf(line, server);
            if (inside) own.Add(index);
        }

        return own;
    }

    private static bool IsHeaderOf(string line, string server)
    {
        var name = line.TrimStart('[').Split(']')[0].Trim();
        return new[] { TableOf(server), TableOf($"\"{server}\"") }.Any(table =>
            name == table || name.StartsWith(table + ".", StringComparison.Ordinal));
    }

    private static List<string> Trimmed(List<string> lines)
    {
        var trimmed = lines.ToList();
        while (trimmed.Count > 0 && trimmed[^1].Length == 0) trimmed.RemoveAt(trimmed.Count - 1);
        return trimmed;
    }
}
