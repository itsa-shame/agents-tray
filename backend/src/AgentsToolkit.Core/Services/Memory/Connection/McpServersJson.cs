using System.Text.Json.Nodes;

namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     The store's entry in a JSON file's <c>mcpServers</c> map (Claude Code's <c>.claude.json</c>, the Antigravity
///     CLI's <c>mcp_config.json</c>): set while connected, removed when not; an entry of that name that is not the
///     tray's (a user's own ai-memory) is left as it is, and reported.
/// </summary>
internal static class McpServersJson
{
    private const string Key = "mcpServers";

    /// <returns>False when the name is taken by an entry that is not the tray's: nothing was changed.</returns>
    public static bool Apply(JsonObject root, MemoryLink link, JsonObject? entry)
    {
        var servers = root[Key] as JsonObject;
        if (servers?[MemoryLink.ServerName] is { } existing && !IsOwn(existing, link)) return false;

        if (entry is null)
        {
            servers?.Remove(MemoryLink.ServerName);
            return true;
        }

        if (servers is null)
        {
            servers = [];
            root[Key] = servers;
        }

        servers[MemoryLink.ServerName] = entry;
        return true;
    }

    /// <summary>Whether the name is taken by an entry of the user's own.</summary>
    public static bool IsForeign(JsonObject root, MemoryLink link)
    {
        return (root[Key] as JsonObject)?[MemoryLink.ServerName] is { } existing && !IsOwn(existing, link);
    }

    /// <summary>The command is the store's program, or the tray's CLI, which names that program among its arguments.</summary>
    private static bool IsOwn(JsonNode entry, MemoryLink link)
    {
        return entry is JsonObject server &&
               (link.IsOwn(MemoryJson.Text(server["command"])) ||
                (server["args"] is JsonArray arguments &&
                 arguments.Any(argument => link.IsOwn(MemoryJson.Text(argument)))));
    }
}
