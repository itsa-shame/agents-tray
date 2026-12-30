using System.Globalization;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.Helpers;

/// <summary>How the Toolkit page and its sheet word the toolkit's facts.</summary>
public static class ToolkitWords
{
    /// <summary>"4 skills · 2 rules · 1 agent · 3 MCP servers".</summary>
    public static string Counts(Texts t, IReadOnlyList<ToolkitCount> counts)
    {
        int Of(ToolkitKind kind) => counts.FirstOrDefault(count => count.Kind == kind)?.Count ?? 0;

        return Texts.Fill(t.ToolkitCounts, Of(ToolkitKind.Skills), Of(ToolkitKind.Rules), Of(ToolkitKind.Agents),
            Of(ToolkitKind.Servers));
    }

    /// <summary>"skill review".</summary>
    public static string Entry(Texts t, ToolkitKind kind, string name)
    {
        var word = kind switch
        {
            ToolkitKind.Skills => t.ToolkitKindSkill,
            ToolkitKind.Rules => t.ToolkitKindRule,
            ToolkitKind.Agents => t.ToolkitKindAgent,
            _ => t.ToolkitKindServer
        };
        return $"{word} {name}";
    }

    public static string Conflict(Texts t, ToolkitConflictInfo conflict, Func<string, string> folderName)
    {
        return conflict is { RemovedIn: { } folder }
            ? Texts.Fill(t.ToolkitMassRemoval, folderName(folder), conflict.Keys.Count)
            : Entry(t, conflict.Kind ?? ToolkitKind.Skills, conflict.Name ?? conflict.Id);
    }

    public static string Variant(Texts t, ToolkitConflictInfo conflict, ToolkitVariantInfo variant,
        Func<string, string> folderName)
    {
        var mass = conflict.RemovedIn is not null;
        return variant.Kind switch
        {
            ToolkitVariantKind.Removed => mass ? t.ToolkitVariantRemoveAll : t.ToolkitVariantRemoved,
            ToolkitVariantKind.Restore => Texts.Fill(t.ToolkitVariantRestore, folderName(conflict.RemovedIn ?? "")),
            _ when variant.Folders.Contains("toolkit") => t.ToolkitVariantToolkit,
            _ => Texts.Fill(t.ToolkitVariantFrom, string.Join(", ", variant.Folders.Select(folderName)))
        };
    }

    /// <summary>A folder's changes: its name, then a line each, notes and the reason it is not written under it.</summary>
    public static IEnumerable<string> Changes(Texts t, ToolkitFolderChanges folder, Func<string, string> folderName)
    {
        yield return folderName(folder.Folder);
        foreach (var change in folder.Changes)
        {
            var verb = change.Change switch
            {
                ToolkitChangeKind.Added => t.ToolkitChangeAdded,
                ToolkitChangeKind.Replaced => t.ToolkitChangeReplaced,
                _ => t.ToolkitChangeRemoved
            };
            var line = $"    {verb} · {Entry(t, change.Kind, change.Name)}";
            yield return change.NotHere is { } reason ? $"{line} — {NotHere(t, reason)}" : line;
            foreach (var note in change.Notes) yield return "        " + Note(t, note);
        }
    }

    public static string NotHere(Texts t, NotHereReason reason)
    {
        return reason switch
        {
            NotHereReason.Unsupported => t.ToolkitNotHereUnsupported,
            NotHereReason.Protected => t.ToolkitNotHereProtected,
            _ => t.ToolkitNotHereOtherOs
        };
    }

    public static string Note(Texts t, ToolkitNote note)
    {
        return note.Kind switch
        {
            ToolkitNoteKind.AgentOnlyFields => Texts.Fill(t.ToolkitNoteOwnSettings, note.Detail ?? ""),
            ToolkitNoteKind.ShellInjection => t.ToolkitNoteShellInjection,
            ToolkitNoteKind.AgentVariables => t.ToolkitNoteAgentVariables,
            ToolkitNoteKind.CodexMetadata => t.ToolkitNoteCodexMetadata,
            ToolkitNoteKind.ScopeLost => t.ToolkitNoteScopeLost,
            ToolkitNoteKind.TooLarge => Texts.Fill(t.ToolkitNoteTooLarge, note.Detail ?? ""),
            ToolkitNoteKind.Unsupported => t.ToolkitNotHereUnsupported,
            _ => t.ToolkitNotHereProtected
        };
    }

    /// <summary>When the last pass ended, local time.</summary>
    public static string When(DateTimeOffset at)
    {
        return at.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
