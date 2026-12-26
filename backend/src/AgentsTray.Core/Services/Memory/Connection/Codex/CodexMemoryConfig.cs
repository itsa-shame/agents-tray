using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Memory.Connection.Codex;

/// <summary>
///     The store's MCP server in a Codex <c>config.toml</c>: the tables <c>[mcp_servers.ai-memory]</c> (the stdio
///     bridge, its read tools approved) and one per tool that changes or deletes something (asked every time), as the
///     store's own installer marks them (ai-memory 3.7.5). Edited by whole tables, line by line: every other line of
///     the file stays as it was. A table of that name that is not the tray's (a user's own ai-memory) is left alone.
/// </summary>
public static class CodexMemoryConfig
{
    private const string Table = "mcp_servers." + MemoryLink.ServerName;
    private const string QuotedTable = "mcp_servers.\"" + MemoryLink.ServerName + "\"";

    /// <summary>The store's tools Codex asks about every time.</summary>
    private static readonly string[] AskedTools =
    [
        "memory_delete_page", "memory_feedback", "memory_forget_sweep", "memory_handoff_accept",
        "memory_handoff_cancel", "memory_message_cancel", "memory_message_pop", "memory_patch_page",
        "memory_restore_page", "memory_write_pages_batch"
    ];

    /// <summary>The text with the store's tables, or without them; the text as it was when nothing changes.</summary>
    /// <param name="foreign">The name is taken by a table that is not the tray's: the file is left as it is.</param>
    public static string? With(string? toml, MemoryLink link, bool connected, out bool foreign)
    {
        var text = toml ?? "";
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        var own = OwnLines(lines);
        var current = own.Select(index => lines[index]).ToList();
        foreign = current.Count > 0 && !current.Exists(line => link.IsOwn(line) || link.IsOwn(line.Replace(@"\\", @"\")));
        if (foreign) return toml;

        var wanted = connected ? Block(link) : [];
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

    /// <summary>The indexes of the lines of the store's tables: each header and what follows it up to the next header.</summary>
    private static HashSet<int> OwnLines(List<string> lines)
    {
        var own = new HashSet<int>();
        var inside = false;
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index].Trim();
            if (line.StartsWith('[')) inside = IsStoreHeader(line);
            if (inside) own.Add(index);
        }

        return own;
    }

    private static bool IsStoreHeader(string line)
    {
        var name = line.TrimStart('[').Split(']')[0].Trim();
        return name == Table || name == QuotedTable ||
               name.StartsWith(Table + ".", StringComparison.Ordinal) ||
               name.StartsWith(QuotedTable + ".", StringComparison.Ordinal);
    }

    private static List<string> Block(MemoryLink link)
    {
        var (command, arguments) = link.ServerCommand(AgentKind.Codex, false);
        var block = new List<string>
        {
            $"[{Table}]",
            $"command = {Text(command)}",
            $"args = [{string.Join(", ", arguments.Select(Text))}]",
            "default_tools_approval_mode = \"approve\""
        };
        foreach (var tool in AskedTools)
        {
            block.Add("");
            block.Add($"[{Table}.tools.{tool}]");
            block.Add("approval_mode = \"prompt\"");
        }

        return block;
    }

    /// <summary>A TOML string: literal (single quotes, nothing escaped) unless the value has a single quote.</summary>
    private static string Text(string value)
    {
        return value.Contains('\'')
            ? "\"" + value.Replace(@"\", @"\\").Replace("\"", "\\\"") + "\""
            : "'" + value + "'";
    }

    private static List<string> Trimmed(List<string> lines)
    {
        var trimmed = lines.ToList();
        while (trimmed.Count > 0 && trimmed[^1].Length == 0) trimmed.RemoveAt(trimmed.Count - 1);
        return trimmed;
    }
}
