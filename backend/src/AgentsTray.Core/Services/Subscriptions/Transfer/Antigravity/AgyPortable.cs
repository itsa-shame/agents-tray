using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;

/// <summary>
///     What an Antigravity folder holds that another agent can take: <c>config/skills/</c>, <c>config/rules/</c>, <c>config/agents/</c>, the
///     <c>mcpServers</c> of <c>config/mcp_config.json</c> and <c>GEMINI.md</c>.
/// </summary>
public static class AgyPortable
{
    public const string InstructionsFile = "GEMINI.md";

    private static readonly string SkillsFolder = Path.Combine("config", "skills");
    private static readonly string RulesFolder = Path.Combine("config", "rules");
    private static readonly string AgentsFolder = Path.Combine("config", "agents");

    /// <summary>Antigravity's subagents: <c>config/agents/&lt;name&gt;.md</c> or <c>&lt;name&gt;/agent.md</c>, one level.</summary>
    private static readonly MarkdownAgentFormat AgentFormat = new("agy-agent", false, "agent.md");

    public static IReadOnlyList<IPortableStore> Stores()
    {
        return
        [
            new SkillFolderStore(SkillsFolder, SkillTraits.None),
            new RuleFilesStore(RulesFolder, new AgyRuleFormat()),
            new AgentFilesStore(AgentsFolder, AgentFormat),
            new JsonServersStore(home => Path.Combine(home, AgySubscriptions.McpServers.RelativePath),
                new AgyServerFormat()),
            new InstructionsStore(InstructionsFile, [ManagedBlocks.ServerNotes])
        ];
    }
}
