using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.WinUI.Resources;

/// <summary>
///     The texts of a copy between agents of different kinds (docs/shared-memory/PLAN.md, T1 to T7): the form under
///     the subscriptions table, the sources of a new subscription, and each change the backend's preview lists with
///     what the target agent will not honour of it. The backend gives kinds; these word them.
/// </summary>
public sealed partial class Texts
{
    public string TransferButton => Get();
    public string TransferTitle => Get();
    public string TransferHelp => Get();
    public string TransferTargetField => Get();
    public string TransferKindsField => Get();
    public string TransferKindSkills => Get();
    public string TransferKindRules => Get();
    public string TransferKindServers => Get();
    public string TransferKindInstructions => Get();
    public string TransferApply => Get();
    public string TransferNoTargets => Get();
    public string TransferSkipped => Get();
    public string TransferEntrySkill => Get();
    public string TransferEntryRule => Get();
    public string TransferEntryServer => Get();
    public string TransferEntryInstructions => Get();
    public string TransferFrom => Get();
    public string TransferNoteAgentOnlyFields => Get();
    public string TransferNoteShellInjection => Get();
    public string TransferNoteAgentVariables => Get();
    public string TransferNoteCodexMetadata => Get();
    public string TransferNoteScopeLost => Get();
    public string TransferNoteTooLarge => Get();
    public string TransferNoteShadowed => Get();
    public string TransferNoteUnsupported => Get();
    public string TransferNoteProtected => Get();
    public string TransferDone => Get();
    public string TransferDoneNoBackup => Get();
    public string AddSourcesField => Get();
    public string AddSourcesHelp => Get();
    public string AddSourcesPreviewField => Get();
    public string AddSourcesNothing => Get();
    public string AddSourceName => Get();

    /// <summary>A check box of the copy form: the kind, the instructions with the two files' names.</summary>
    public string TransferKindName(TransferKind kind, AgentKind source, AgentKind target)
    {
        return kind switch
        {
            TransferKind.Skills => TransferKindSkills,
            TransferKind.Rules => TransferKindRules,
            TransferKind.Servers => TransferKindServers,
            _ => Fill(TransferKindInstructions, $"{InstructionsFile(source)} → {InstructionsFile(target)}")
        };
    }

    /// <summary>"added · skill review", then a line for each thing the target agent will not honour of it.</summary>
    /// <param name="target">The agent written to.</param>
    /// <param name="sourceName">A source subscription's name, by its id.</param>
    /// <param name="namesSource">Several sources: each line says which one its entry comes from.</param>
    public IReadOnlyList<string> TransferLines(TransferChange change, AgentKind target, Func<string, string> sourceName,
        bool namesSource)
    {
        var verb = change.Skipped ? TransferSkipped
            : change.Change == SyncChangeKind.Replaced ? SyncReplaced
            : SyncAdded;
        var entry = change.Kind switch
        {
            TransferKind.Skills => Fill(TransferEntrySkill, change.Name),
            TransferKind.Rules => Fill(TransferEntryRule, change.Name),
            TransferKind.Servers => Fill(TransferEntryServer, change.Name),
            _ => TransferEntryInstructions
        };
        if (namesSource) entry = Fill(TransferFrom, entry, sourceName(change.SourceId));

        var agent = AgentKinds.DisplayName(target);
        return [$"{verb} · {entry}", .. change.Notes.Select(note => "    " + TransferNoteText(note, agent, sourceName))];
    }

    private string TransferNoteText(TransferNote note, string agent, Func<string, string> sourceName)
    {
        return note.Kind switch
        {
            TransferNoteKind.AgentOnlyFields => Fill(TransferNoteAgentOnlyFields, agent, note.Detail ?? ""),
            TransferNoteKind.ShellInjection => Fill(TransferNoteShellInjection, agent),
            TransferNoteKind.AgentVariables => Fill(TransferNoteAgentVariables, agent),
            TransferNoteKind.CodexMetadata => TransferNoteCodexMetadata,
            TransferNoteKind.ScopeLost => Fill(TransferNoteScopeLost, agent),
            TransferNoteKind.TooLarge => Fill(TransferNoteTooLarge, agent, note.Detail ?? ""),
            TransferNoteKind.Shadowed => Fill(TransferNoteShadowed, sourceName(note.Detail ?? "")),
            TransferNoteKind.Protected => TransferNoteProtected,
            _ => Fill(TransferNoteUnsupported, agent)
        };
    }

    /// <summary>The agent's instructions for every project, by the file's name.</summary>
    private static string InstructionsFile(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => "CLAUDE.md",
            AgentKind.Codex => "AGENTS.md",
            _ => "GEMINI.md"
        };
    }
}
