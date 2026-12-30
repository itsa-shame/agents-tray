using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Connection.Claude;

/// <summary>
///     The shared memory's entries in a Claude Code folder (docs/shared-memory/PLAN.md, decision 5): the lifecycle
///     hooks in <c>settings.json</c> and the store's MCP server in <c>.claude.json</c>. The events, their names for the
///     store and their time limits are the ones the store's own installer writes for Claude Code (ai-memory 3.7.5). On
///     Windows a hook is the program with its arguments (no shell); on macOS and Linux one line for sh.
/// </summary>
public static class ClaudeMemoryEntries
{
    /// <summary>The store's name of the agent.</summary>
    public const string Agent = "claude-code";

    private static readonly (string Event, string Name, int Seconds)[] Hooks =
    [
        ("SessionStart", "session-start", 30), ("UserPromptSubmit", "user-prompt-submit", 30),
        ("PreToolUse", "pre-tool-use", 10), ("PostToolUse", "post-tool-use", 10),
        ("PostToolUseFailure", "post-tool-use", 10), ("PreCompact", "pre-compact", 30), ("Stop", "stop", 10),
        ("StopFailure", "stop", 10), ("Interrupt", "stop", 10), ("SessionEnd", "session-end", 15),
        ("SubagentStart", "subagent-start", 10), ("SubagentStop", "subagent-stop", 10)
    ];

    /// <summary><c>settings.json</c> with the store's hooks, or without them; the text as it was when nothing changes.</summary>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithHooks(string? json, MemoryLink link, bool connected)
    {
        return MemoryJson.Edit(json, "settings.json", root => GroupedHooksJson.Apply(root, link,
            connected ? Hooks.Select(hook => (hook.Event, Handler(link, hook.Name, hook.Seconds))) : []));
    }

    /// <summary><c>.claude.json</c> with the store's MCP server, or without it.</summary>
    /// <param name="foreign">The name is taken by an entry that is not the tray's: the file is left as it is.</param>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithServer(string? json, MemoryLink link, bool connected, out bool foreign)
    {
        var taken = false;
        var (command, arguments) = link.ServerCommand(AgentKind.Claude, true);
        var text = MemoryJson.Edit(json, ".claude.json", root => taken = !McpServersJson.Apply(root, link,
            connected
                ? new JsonObject
                {
                    ["type"] = "stdio",
                    ["command"] = command,
                    ["args"] = MemoryJson.Strings(arguments)
                }
                : null));
        foreign = taken;
        return text;
    }

    private static JsonObject Handler(MemoryLink link, string name, int seconds)
    {
        var arguments = link.HookArguments(name, Agent);
        return link.Os == HostOs.Windows
            ? new JsonObject
            {
                ["type"] = "command",
                ["command"] = link.Executable,
                ["args"] = MemoryJson.Strings(arguments),
                ["timeout"] = seconds
            }
            : new JsonObject
            {
                ["type"] = "command",
                ["command"] = ShellLines.Posix(link.Executable, arguments),
                ["timeout"] = seconds
            };
    }
}
