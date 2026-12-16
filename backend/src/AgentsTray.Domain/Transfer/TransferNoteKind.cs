namespace AgentsTray.Domain.Transfer;

/// <summary>What a preview tells about an entry that will not be the same under the target agent; the clients word each.</summary>
public enum TransferNoteKind
{
    /// <summary>The skill's frontmatter has fields only its own agent reads (<see cref="TransferNote.Detail" />: their names).</summary>
    AgentOnlyFields,

    /// <summary>The skill runs a shell command as it loads (Claude Code's <c>!`…`</c>); another agent shows the text.</summary>
    ShellInjection,

    /// <summary>The skill takes arguments Claude Code's way (<c>$ARGUMENTS</c>, <c>${CLAUDE_…}</c>).</summary>
    AgentVariables,

    /// <summary>The skill carries Codex's own <c>agents/openai.yaml</c>, which only Codex reads.</summary>
    CodexMetadata,

    /// <summary>
    ///     The rule will be read more often than where it comes from: a rule for some files goes into Codex's one file
    ///     (its files named in a line), a rule Antigravity loads on demand becomes one that is always read.
    /// </summary>
    ScopeLost,

    /// <summary>Larger than the target agent reads (<see cref="TransferNote.Detail" />: the limit in bytes).</summary>
    TooLarge,

    /// <summary>An earlier source has an entry of the same name: that one is taken (<see cref="TransferNote.Detail" />: its subscription).</summary>
    Shadowed,

    /// <summary>The target agent cannot have it (an SSE server): left out.</summary>
    Unsupported,

    /// <summary>
    ///     The target has an entry of that name that is not the copy's to replace (a skill its account syncs from
    ///     claude.ai): left out.
    /// </summary>
    Protected
}
