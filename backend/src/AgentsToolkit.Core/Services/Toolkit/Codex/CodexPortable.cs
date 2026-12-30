using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Formats;
using AgentsToolkit.Core.Services.Toolkit.Stores;

namespace AgentsToolkit.Core.Services.Toolkit.Codex;

/// <summary>
///     What a Codex folder holds that another agent can take: <c>skills/</c>, <c>agents/</c>, the rules block and the text of its
///     <c>AGENTS.md</c>, and the <c>[mcp_servers.*]</c> tables of its <c>config.toml</c>.
/// </summary>
public static class CodexPortable
{
    /// <summary>Codex's custom agents: <c>agents/*.toml</c> of its home.</summary>
    public const string AgentsFolder = "agents";

    public static IReadOnlyList<IPortableStore> Stores()
    {
        return
        [
            new SkillFolderStore(CodexSubscriptions.Skills.RelativePath, SkillTraits.CodexMetadata),
            new CodexRulesStore(),
            new AgentFilesStore(AgentsFolder, new CodexAgentFormat()),
            new CodexServersStore()
        ];
    }
}
