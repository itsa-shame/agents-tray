using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Claude;

/// <summary>
///     What a Claude Code folder holds that another agent can take: <c>skills/</c> (without the skills synced from
///     claude.ai), <c>rules/</c>, <c>agents/</c>, the <c>mcpServers</c> of its <c>.claude.json</c> and <c>CLAUDE.md</c>.
/// </summary>
public static class ClaudePortable
{
    /// <summary>Claude Code's subagents: <c>agents/**/*.md</c>, named by their frontmatter.</summary>
    public static readonly MarkdownAgentFormat AgentFormat = new("claude-agent", true, null);

    public static IReadOnlyList<IPortableStore> Stores(ClaudePaths main)
    {
        return
        [
            new SkillFolderStore(ClaudeSubscriptions.Skills.RelativePath, SkillTraits.ClaudeExtras,
                ClaudeSubscriptions.IsSyncedSkill),
            new RuleFilesStore(ClaudeSubscriptions.Rules.RelativePath, new ClaudeRuleFormat()),
            new AgentFilesStore(ClaudeSubscriptions.Agents.RelativePath, AgentFormat),
            new JsonServersStore(main.GlobalConfigFileOf, new ClaudeServerFormat()),
            new InstructionsStore(ClaudeSubscriptions.Instructions.RelativePath, [ManagedBlocks.ServerNotes])
        ];
    }
}
