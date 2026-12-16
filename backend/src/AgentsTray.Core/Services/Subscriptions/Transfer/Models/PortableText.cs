namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     The instructions for every project (Claude Code's <c>CLAUDE.md</c>, Codex's <c>AGENTS.md</c>, Antigravity's
///     <c>GEMINI.md</c>) without the blocks a program keeps there. A folder has one, so its name is empty.
/// </summary>
public sealed record PortableText(string Text) : PortableItem("");
