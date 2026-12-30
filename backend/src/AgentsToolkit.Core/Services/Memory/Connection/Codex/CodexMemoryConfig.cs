using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Connection.Codex;

/// <summary>
///     The store's MCP server in a Codex <c>config.toml</c>: the tables <c>[mcp_servers.ai-memory]</c> (the stdio
///     bridge, its read tools approved) and one per tool that changes or deletes something (asked every time), as the
///     store's own installer marks them (ai-memory 3.7.5). Edited by whole tables, line by line: every other line of
///     the file stays as it was. A table of that name that is not the tray's (a user's own ai-memory) is left alone.
/// </summary>
public static class CodexMemoryConfig
{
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
        return CodexServerTables.With(toml, MemoryLink.ServerName, link.IsOwn, connected ? Block(link) : [],
            out foreign);
    }

    private static List<string> Block(MemoryLink link)
    {
        var (command, arguments) = link.ServerCommand(AgentKind.Codex, false);
        var table = CodexServerTables.TableOf(MemoryLink.ServerName);
        var block = new List<string>
        {
            $"[{table}]",
            $"command = {CodexServerTables.Text(command)}",
            $"args = [{string.Join(", ", arguments.Select(CodexServerTables.Text))}]",
            "default_tools_approval_mode = \"approve\""
        };
        foreach (var tool in AskedTools)
        {
            block.Add("");
            block.Add($"[{table}.tools.{tool}]");
            block.Add("approval_mode = \"prompt\"");
        }

        return block;
    }
}
