using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     What an agent's entries point at to reach the shared memory's store (docs/shared-memory/PLAN.md, decision 5): the
///     store's program in the tray's memory folder and the store's data folder. No address and no token are written
///     into an agent's files: the program reads both from the data folder, so a port the tray changes later is followed.
/// </summary>
/// <param name="Root">The tray's memory folder (<see cref="Paths.AppPaths.MemoryDir" />): what is under it is the tray's.</param>
public sealed record MemoryLink(string Root, string Executable, string DataDir, HostOs Os)
{
    /// <summary>
    ///     The tray's CLI, which carries the agent's calls to the bridge and records the pages they write
    ///     (<c>memory-bridge</c>; docs/memory-browser/PLAN.md); null: the agent runs the bridge itself and nothing is
    ///     recorded (a server's part, whose key names the server in the store).
    /// </summary>
    public string? Cli { get; init; }

    /// <summary>The subscription whose folder gets the entries; the CLI records it with the writes.</summary>
    public string? AccountId { get; init; }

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

    /// <summary>What an agent's MCP entry runs: the bridge through the tray's CLI, or by itself (<see cref="Cli" />).</summary>
    /// <param name="sessionAware">Claude Code only: the bridge passes the session's id on.</param>
    public (string Command, IReadOnlyList<string> Arguments) ServerCommand(AgentKind agent, bool sessionAware)
    {
        var bridge = BridgeArguments(sessionAware);
        if (Cli is null) return (Executable, bridge);

        string[] account = AccountId is { } id ? ["--account", id] : [];
        return (Cli, ["memory-bridge", "--agent", AgentKinds.Code(agent), .. account, "--", Executable, .. bridge]);
    }

    /// <summary>One lifecycle event sent to the store (queued in the data folder while the store is away).</summary>
    /// <param name="agent">The store's name of the agent: <c>claude-code</c>, <c>codex</c>, <c>antigravity-cli</c>.</param>
    public IReadOnlyList<string> HookArguments(string eventName, string agent)
    {
        return ["--data-dir", DataDir, "hook", "--event", eventName, "--agent", agent];
    }
}
