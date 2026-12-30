using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Memory.Connection.Codex;

/// <summary>
///     The shared memory's entries in a Codex folder (docs/shared-memory/PLAN.md, decisions 5 and 6): the lifecycle
///     hooks in <c>hooks.json</c> (Codex asks the user to review new hooks once, in <c>/hooks</c>) and the store's MCP
///     server in <c>config.toml</c> (<see cref="CodexMemoryConfig" />). A hook is one line for the shell Codex runs it
///     through: PowerShell on Windows, sh elsewhere. The events are the ones the store's own installer writes for Codex
///     (ai-memory 3.7.5).
/// </summary>
public static class CodexMemoryEntries
{
    /// <summary>The store's name of the agent.</summary>
    public const string Agent = "codex";

    private static readonly (string Event, string Name)[] Hooks =
    [
        ("SessionStart", "session-start"), ("UserPromptSubmit", "user-prompt-submit"), ("PreToolUse", "pre-tool-use"),
        ("PostToolUse", "post-tool-use"), ("PreCompact", "pre-compact"), ("Stop", "stop"), ("Interrupt", "stop"),
        ("SessionEnd", "session-end")
    ];

    /// <summary><c>hooks.json</c> with the store's hooks, or without them; the text as it was when nothing changes.</summary>
    /// <exception cref="FormatException">The file is not a JSON object.</exception>
    public static string? WithHooks(string? json, MemoryLink link, bool connected)
    {
        return MemoryJson.Edit(json, "hooks.json", root => GroupedHooksJson.Apply(root, link,
            connected ? Hooks.Select(hook => (hook.Event, Handler(link, hook.Name))) : []));
    }

    private static JsonObject Handler(MemoryLink link, string name)
    {
        var arguments = link.HookArguments(name, Agent);
        return new JsonObject
        {
            ["type"] = "command",
            ["command"] = link.Os == HostOs.Windows
                ? ShellLines.PowerShell(link.Executable, arguments)
                : ShellLines.Posix(link.Executable, arguments)
        };
    }
}
