namespace AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

/// <summary>What an agent honours of a skill beyond the Agent Skills format all of them read.</summary>
[Flags]
public enum SkillTraits
{
    None = 0,

    /// <summary>
    ///     Claude Code's own: its frontmatter fields (<c>allowed-tools</c>, <c>context</c>, <c>hooks</c>, <c>paths</c>…),
    ///     a shell command run as the skill loads (<c>!`…`</c>), and its arguments (<c>$ARGUMENTS</c>).
    /// </summary>
    ClaudeExtras = 1,

    /// <summary>Codex's <c>agents/openai.yaml</c> beside the skill.</summary>
    CodexMetadata = 2
}
