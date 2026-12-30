namespace AgentsToolkit.Domain.Toolkit;

/// <summary>
///     A kind of entries the shared toolkit keeps in step across the connected subscriptions (docs/shared-toolkit/PLAN.md,
///     U1): each is read into a form no agent owns and written in each agent's own.
/// </summary>
public enum ToolkitKind
{
    /// <summary>Skills: a folder with a <c>SKILL.md</c> each, the same format for the three agents.</summary>
    Skills,

    /// <summary>Rules: Claude Code's and Antigravity's rule files, a block of Codex's <c>AGENTS.md</c>.</summary>
    Rules,

    /// <summary>
    ///     Subagents: Claude Code's <c>agents/*.md</c>, Codex's <c>agents/*.toml</c>, Antigravity's
    ///     <c>config/agents/*.md</c> (docs/shared-toolkit/PLAN.md, K10).
    /// </summary>
    Agents,

    /// <summary>MCP servers, but for the tray's own (the shared memory's).</summary>
    Servers
}
