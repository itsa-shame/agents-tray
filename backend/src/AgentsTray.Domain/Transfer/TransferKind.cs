namespace AgentsTray.Domain.Transfer;

/// <summary>
///     What a subscription's folder can take from a subscription of another agent (docs/shared-memory/PLAN.md, T1 to
///     T7): each is read into a form no agent owns and written in the target agent's own.
/// </summary>
public enum TransferKind
{
    /// <summary>Skills: a folder with a <c>SKILL.md</c> each, the same format for the three agents.</summary>
    Skills,

    /// <summary>Rules: Claude Code's and Antigravity's rule files, a block of Codex's <c>AGENTS.md</c>.</summary>
    Rules,

    /// <summary>MCP servers, but for the tray's own (the shared memory's).</summary>
    Servers,

    /// <summary>The agent's instructions file: <c>CLAUDE.md</c>, <c>AGENTS.md</c>, <c>GEMINI.md</c>.</summary>
    Instructions
}
