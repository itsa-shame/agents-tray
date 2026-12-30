using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Connection.Antigravity;

/// <summary>
///     The shared memory's entries in an Antigravity CLI folder (docs/shared-memory/PLAN.md, decision 5): the store's
///     MCP server in <c>config/mcp_config.json</c>, its lifecycle hooks as the group <c>ai-memory</c> in
///     <c>config/hooks.json</c>, and the permission to call the server's tools in
///     <c>antigravity-cli/settings.json</c> (without it print mode denies every call). A hook is one line for the shell
///     the CLI runs it through: cmd.exe on Windows, sh elsewhere. The events are the ones the store's own installer
///     writes for the Antigravity CLI (ai-memory 3.7.5).
/// </summary>
public static class AgyMemoryEntries
{
    /// <summary>The store's name of the agent.</summary>
    public const string Agent = "antigravity-cli";

    /// <summary>Every tool of the store's server, as the CLI's permission rules name them.</summary>
    public const string Permission = "mcp(" + MemoryLink.ServerName + "/*)";

    /// <summary>The CLI's own time limit for the server, in milliseconds, as the store's installer sets it.</summary>
    private const int ServerTimeout = 5000;

    private static readonly (string Event, string Name)[] ToolHooks =
        [("PreToolUse", "pre-tool-use"), ("PostToolUse", "post-tool-use")];

    private static readonly (string Event, string Name)[] PlainHooks =
        [("SessionStart", "session-start"), ("PreInvocation", "pre-invocation"), ("Stop", "stop")];

    /// <summary><c>mcp_config.json</c> with the store's MCP server, or without it.</summary>
    /// <param name="foreign">The name is taken by an entry that is not the tray's: the file is left as it is.</param>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithServer(string? json, MemoryLink link, bool connected, out bool foreign)
    {
        var taken = false;
        var (command, arguments) = link.ServerCommand(AgentKind.Antigravity, false);
        var text = MemoryJson.Edit(json, "mcp_config.json", root => taken = !McpServersJson.Apply(root, link,
            connected
                ? new JsonObject
                {
                    ["command"] = command,
                    ["args"] = MemoryJson.Strings(arguments),
                    ["timeout"] = ServerTimeout
                }
                : null));
        foreign = taken;
        return text;
    }

    /// <summary><c>hooks.json</c> with the store's group of hooks, or without it; a group of that name with no command of the tray's stays.</summary>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithHooks(string? json, MemoryLink link, bool connected)
    {
        return MemoryJson.Edit(json, "hooks.json", root =>
        {
            if (root[MemoryLink.ServerName] is { } existing && !IsOwn(existing, link)) return;

            root.Remove(MemoryLink.ServerName);
            if (!connected) return;

            var group = new JsonObject();
            foreach (var (name, eventName) in ToolHooks)
                group[name] = new JsonArray(new JsonObject
                {
                    ["matcher"] = "", ["hooks"] = new JsonArray(Handler(link, eventName))
                });
            foreach (var (name, eventName) in PlainHooks) group[name] = new JsonArray(Handler(link, eventName));
            root[MemoryLink.ServerName] = group;
        });
    }

    /// <summary><c>settings.json</c> with the permission for the server's tools among <c>permissions.allow</c>, or without it.</summary>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithPermission(string? json, bool connected)
    {
        return MemoryJson.Edit(json, "settings.json", root =>
        {
            var permissions = root["permissions"] as JsonObject;
            var allow = permissions?["allow"] as JsonArray;
            var present = allow?.FirstOrDefault(rule => MemoryJson.Text(rule) == Permission);
            if (connected == present is not null) return;

            if (!connected)
            {
                allow!.Remove(present);
                return;
            }

            if (permissions is null)
            {
                permissions = [];
                root["permissions"] = permissions;
            }

            if (allow is null)
            {
                allow = [];
                permissions["allow"] = allow;
            }

            allow.Add(Permission);
        });
    }

    private static JsonObject Handler(MemoryLink link, string eventName)
    {
        var arguments = link.HookArguments(eventName, Agent);
        return new JsonObject
        {
            ["type"] = "command",
            ["command"] = link.Os == HostOs.Windows
                ? ShellLines.Cmd(link.Executable, arguments)
                : ShellLines.Posix(link.Executable, arguments)
        };
    }

    /// <summary>Whether a hooks group holds a command of the tray's memory folder, at any depth.</summary>
    private static bool IsOwn(JsonNode node, MemoryLink link)
    {
        return node switch
        {
            JsonObject item => item.Any(pair => pair.Key == "command"
                ? link.IsOwn(MemoryJson.Text(pair.Value))
                : pair.Value is not null && IsOwn(pair.Value, link)),
            JsonArray items => items.Any(item => item is not null && IsOwn(item, link)),
            _ => false
        };
    }
}
