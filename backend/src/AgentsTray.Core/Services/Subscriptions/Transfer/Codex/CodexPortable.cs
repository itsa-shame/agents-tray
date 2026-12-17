using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     What a Codex folder holds that another agent can take: <c>skills/</c>, the rules block and the text of its
///     <c>AGENTS.md</c>, and the <c>[mcp_servers.*]</c> tables of its <c>config.toml</c>.
/// </summary>
public static class CodexPortable
{
    public static IReadOnlyList<IPortableStore> Stores()
    {
        return
        [
            new SkillFolderStore(CodexSubscriptions.Skills.RelativePath, SkillTraits.CodexMetadata),
            new CodexRulesStore(),
            new CodexServersStore(),
            new InstructionsStore(CodexRulesStore.FileName, [ManagedBlocks.ServerNotes, CodexRulesBlock.Markers],
                CodexRulesStore.MaxBytes)
        ];
    }
}
