using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Memory.Store;

namespace AgentsTray.Core.Services.Memory.Connection;

/// <summary>
///     What an agent's entries point at to reach the shared memory's store (docs/shared-memory/PLAN.md, decision 5): the
///     store's program in the tray's memory folder and the store's data folder. No address and no token are written
///     into an agent's files: the program reads both from the data folder, so a port the tray changes later is followed.
/// </summary>
/// <param name="Root">The tray's memory folder (<see cref="Paths.AppPaths.MemoryDir" />): what is under it is the tray's.</param>
public sealed record MemoryLink(string Root, string Executable, string DataDir, HostOs Os)
{
    /// <summary>The name the store's MCP server has in every agent.</summary>
    public const string ServerName = "ai-memory";

    public static MemoryLink Of(MemoryFiles files, HostOs os)
    {
        return new MemoryLink(files.Root, files.Executable, files.DataDir, os);
    }

    /// <summary>
    ///     Whether a program path or a command line names a program of the tray's memory folder, of this version or an
    ///     earlier one: an entry of the user's own ai-memory is never the tray's to change.
    /// </summary>
    public bool IsOwn(string? text)
    {
        return text is { Length: > 0 } &&
               text.Contains(Root, Os == HostOs.Windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    /// <summary>The store's MCP bridge: a stdio server that stays up while the store is away and answers again after.</summary>
    /// <param name="sessionAware">Claude Code only: the bridge passes the session's id on.</param>
    public IReadOnlyList<string> BridgeArguments(bool sessionAware)
    {
        return sessionAware
            ? ["mcp-bridge", "--data-dir", DataDir]
            : ["mcp-bridge", "--no-session-id", "--data-dir", DataDir];
    }

    /// <summary>One lifecycle event sent to the store (queued in the data folder while the store is away).</summary>
    /// <param name="agent">The store's name of the agent: <c>claude-code</c>, <c>codex</c>, <c>antigravity-cli</c>.</param>
    public IReadOnlyList<string> HookArguments(string eventName, string agent)
    {
        return ["--data-dir", DataDir, "hook", "--event", eventName, "--agent", agent];
    }
}
