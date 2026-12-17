namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     A subagent: its name, when to use it, and its instructions. Claude Code keeps it as <c>agents/&lt;file&gt;.md</c>
///     and Antigravity as <c>config/agents/&lt;file&gt;.md</c> (frontmatter, then the instructions), Codex as
///     <c>agents/&lt;file&gt;.toml</c> (<c>developer_instructions</c>). The name inside the file names it, not the file.
///     What only one agent knows about it (its model, its tools, permissions) is not carried: <see cref="Extras" />
///     names it for the preview.
/// </summary>
/// <param name="Name">The <c>name</c> the file gives; the file's name when it gives none.</param>
/// <param name="Description">When the agent should be used.</param>
/// <param name="Instructions">Its system prompt: the Markdown after the frontmatter, Codex's <c>developer_instructions</c>.</param>
public sealed record PortableAgent(string Name, string Description, string Instructions) : PortableItem(Name)
{
    /// <summary>The settings of the entry that are not carried, by their names in its agent's file.</summary>
    public IReadOnlyList<string> Extras { get; init; } = [];
}
