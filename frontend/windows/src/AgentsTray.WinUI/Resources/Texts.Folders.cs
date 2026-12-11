using AgentsTray.Domain.Folders;
using AgentsTray.WinUI.Common.Text;

namespace AgentsTray.WinUI.Resources;

/// <summary>
///     The texts of folder mappings: the Machines page's folders, a mapping's state, conflicts and problems, its own
///     patterns, the review before a folder's first copy (docs/remote-agents/ui.md). The backend gives kinds and raw
///     details; these word them.
/// </summary>
public sealed partial class Texts
{
    public string MachineFoldersField => Get();
    public string MachineFoldersHelp => Get();
    public string ColumnLocalFolder => Get();
    public string ResumeNotMapped => Get();
    public string ColumnServerFolder => Get();
    public string AddFolderMapping => Get();
    public string UnmapFolder => Get();
    public string ExchangeNow => Get();
    public string NoFolders => Get();
    public string FolderPreparingDownload => Get();
    public string FolderPreparingConnecting => Get();
    public string FolderPreparingHistory => Get();
    public string FolderFirstPass => Get();
    public string FolderCopying => Get();
    public string FolderInStep => Get();
    public string FolderSyncing => Get();
    public string FolderPausedState => Get();
    public string FolderStoppedState => Get();
    public string FolderProblemState => Get();
    public string ConflictsOne => Get();
    public string ConflictsFew => Get();
    public string ConflictsMany => Get();
    public string ProgressFiles => Get();
    public string ProgressFilesSoFar => Get();
    public string ProgressBytes => Get();
    public string HistoryExchanged => Get();
    public string LineEndingsLf => Get();
    public string LineEndingsCrlf => Get();
    public string ConflictsField => Get();
    public string ConflictsHelp => Get();
    public string ColumnConflict => Get();
    public string ConflictBothChanged => Get();
    public string ConflictBothCreated => Get();
    public string ConflictKindsDiffer => Get();
    public string ConflictOther => Get();
    public string KeepLocal => Get();
    public string KeepServer => Get();
    public string DivergedField => Get();
    public string DivergedText => Get();
    public string ProblemsField => Get();
    public string FolderProblemDownload => Get();
    public string FolderProblemUnsupported => Get();
    public string FolderProblemDaemon => Get();
    public string FolderProblemSession => Get();
    public string FolderProblemConnection => Get();
    public string FolderProblemScan => Get();
    public string FolderProblemTransition => Get();
    public string FolderProblemHalted => Get();
    public string FolderProblemGitMissing => Get();
    public string FolderProblemHistory => Get();
    public string FolderProblemDiverged => Get();
    public string FolderProblemHistoryWaits => Get();
    public string IgnoresField => Get();
    public string IgnoresHelp => Get();
    public string SaveIgnores => Get();
    public string IgnoreInvalid => Get();
    public string GitRulesField => Get();
    public string GitRulesNone => Get();
    public string UnmapTitle => Get();
    public string UnmapText => Get();
    public string UnmapKeepCopy => Get();
    public string UnmapDeleteCopy => Get();

    // The review before a folder's first copy to a server.
    public string ReviewTitle => Get();
    public string ReviewIntro => Get();
    public string ReviewRepository => Get();
    public string ReviewPlainFolder => Get();
    public string ReviewIgnoredNow => Get();
    public string ReviewIgnoredMore => Get();
    public string ReviewOwnHelp => Get();
    public string ReviewCrlfTitle => Get();
    public string ReviewCrlfText => Get();
    public string ReviewCrlfLf => Get();
    public string ReviewCrlfLfDetail => Get();
    public string ReviewCrlfKeep => Get();
    public string ReviewCrlfKeepDetail => Get();
    public string ReviewCrlfUncommitted => Get();
    public string ReviewConfirmLaunch => Get();
    public string ReviewConfirmMap => Get();
    public string ReviewFirstPassNote => Get();
    public string RefusalFolderMissing => Get();
    public string RefusalLineEndingsNeeded => Get();
    public string RefusalUncommittedChanges => Get();
    public string RefusalGitFailed => Get();

    // Sizes (Formatting.Size): a number, then the unit.
    public string SizeBytes => Get();
    public string SizeKilobytes => Get();
    public string SizeMegabytes => Get();
    public string SizeGigabytes => Get();

    /// <summary>"1 conflict", "3 конфликта".</summary>
    public string ConflictCount(int n)
    {
        return $"{n} {Plural.Pick(Language, n, ConflictsOne, ConflictsFew, ConflictsMany)}";
    }

    /// <summary>A conflict's shape in words.</summary>
    public string ConflictText(FolderConflictKind kind)
    {
        return kind switch
        {
            FolderConflictKind.BothChanged => ConflictBothChanged,
            FolderConflictKind.BothCreated => ConflictBothCreated,
            FolderConflictKind.KindsDiffer => ConflictKindsDiffer,
            _ => ConflictOther
        };
    }

    /// <summary>A mapping's problem in words, with what to do; its raw detail is shown apart.</summary>
    public string FolderProblemText(FolderProblem problem)
    {
        return problem.Kind switch
        {
            FolderProblemKind.Download => FolderProblemDownload,
            FolderProblemKind.Unsupported => FolderProblemUnsupported,
            FolderProblemKind.Daemon => FolderProblemDaemon,
            FolderProblemKind.Session => FolderProblemSession,
            FolderProblemKind.Connection => FolderProblemConnection,
            FolderProblemKind.Scan => Format(FolderProblemScan, problem.Path ?? "?"),
            FolderProblemKind.Transition => Format(FolderProblemTransition, problem.Path ?? "?"),
            FolderProblemKind.Halted => FolderProblemHalted,
            FolderProblemKind.GitMissing => FolderProblemGitMissing,
            FolderProblemKind.History => FolderProblemHistory,
            FolderProblemKind.Diverged => Format(FolderProblemDiverged, RefName(problem.Ref)),
            _ => FolderProblemHistoryWaits
        };
    }

    /// <summary>Why <c>folders.map</c> made no mapping, with its raw detail where it names something.</summary>
    public string RefusalText(FolderRefusal reason, string detail)
    {
        return reason switch
        {
            FolderRefusal.FolderMissing => RefusalFolderMissing,
            FolderRefusal.LineEndingsNeeded => RefusalLineEndingsNeeded,
            FolderRefusal.UncommittedChanges => RefusalUncommittedChanges,
            FolderRefusal.InvalidIgnore => Format(IgnoreInvalid, detail),
            _ => Format(RefusalGitFailed, detail)
        };
    }

    /// <summary>A ref as people name it: <c>refs/heads/main</c> → <c>main</c>, <c>refs/tags/v1</c> → <c>v1</c>.</summary>
    public static string RefName(string? reference)
    {
        if (reference is null) return "?";

        foreach (var prefix in new[] { "refs/heads/", "refs/tags/" })
            if (reference.StartsWith(prefix, StringComparison.Ordinal))
                return reference[prefix.Length..];

        return reference;
    }
}
