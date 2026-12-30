using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common.Text;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>
///     The texts of folder mappings: the Folder sync page, a mapping's state, when it last moved something and from
///     which side, conflicts and problems, its own patterns, the review before a folder's first copy, and the Mutagen
///     page (docs/remote-agents/ui.md). The backend gives kinds and raw details; these word them.
/// </summary>
public sealed partial class Texts
{
    public string SettingsFolderSync => Get();
    public string SettingsMutagen => Get();
    public string SearchWordsFolderSync => Get();
    public string SearchWordsMutagen => Get();
    public string MachineFoldersLink => Get();
    public string FolderSyncNoServers => Get();
    public string FolderSyncOpenMachines => Get();
    public string ColumnSynced => Get();
    public string FolderCopyField => Get();
    public string FolderFilesField => Get();
    public string FolderHistoryField => Get();
    public string FolderLineEndingsField => Get();
    public string SyncSourceLocal => Get();
    public string SyncSourceServer => Get();
    public string SyncSourceBoth => Get();
    public string WhenAgo => Get();
    public string FilesSynced => Get();
    public string FilesNotSyncedYet => Get();
    public string HistoryMoved => Get();
    public string HistoryNothingMoved => Get();
    public string HistoryChecked => Get();
    public string HistoryNotRepository => Get();
    public string MutagenHelp => Get();
    public string MutagenVersionField => Get();
    public string MutagenNotDownloaded => Get();
    public string MutagenProgramField => Get();
    public string MutagenDataField => Get();
    public string MutagenDaemonField => Get();
    public string MutagenDaemonRunning => Get();
    public string MutagenDaemonStopped => Get();
    public string MutagenSessionsField => Get();
    public string MutagenNoSessions => Get();
    public string MutagenRefresh => Get();
    public string ColumnServer => Get();
    public string ColumnCycles => Get();
    public string MutagenSessionPaused => Get();
    public string MutagenServerOff => Get();
    public string MutagenNoMapping => Get();
    public string MutagenSideHere => Get();
    public string MutagenSideServer => Get();
    public string MutagenError => Get();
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
    public string IgnoresCount => Get();
    public string OpenIgnores => Get();
    public string PatternsSheetTitle => Get();
    public string GitRulesField => Get();
    public string GitRulesNone => Get();
    public string UnmapTitle => Get();
    public string UnmapText => Get();
    public string UnmapKeepCopy => Get();
    public string UnmapDeleteCopy => Get();
    public string UnmapConfirm => Get();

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

    /// <summary>The side a synchronized change came from: "from this computer", "from the server", "from both sides".</summary>
    public string SyncSource(FolderSource source)
    {
        return source switch
        {
            FolderSource.Local => SyncSourceLocal,
            FolderSource.Server => SyncSourceServer,
            _ => SyncSourceBoth
        };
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
