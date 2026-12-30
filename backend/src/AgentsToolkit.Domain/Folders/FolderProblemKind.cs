namespace AgentsToolkit.Domain.Folders;

/// <summary>Why a mapping does not synchronize, or what it could not carry.</summary>
public enum FolderProblemKind
{
    /// <summary>Mutagen could not be downloaded, or what came does not have the pinned hash.</summary>
    Download,

    /// <summary>There is no Mutagen build for this computer's system (only Windows, macOS and Linux on x64 and arm64).</summary>
    Unsupported,

    /// <summary>Mutagen's daemon could not be started or does not answer.</summary>
    Daemon,

    /// <summary>The synchronization session could not be made or resumed (Mutagen's own error in the detail).</summary>
    Session,

    /// <summary>The session lost the server and is trying again (the detail is Mutagen's last error).</summary>
    Connection,

    /// <summary>A path could not be read on one side (<see cref="FolderProblem.Path" />), for example an absolute link.</summary>
    Scan,

    /// <summary>A path could not be written on one side (<see cref="FolderProblem.Path" />).</summary>
    Transition,

    /// <summary>Mutagen stopped: one side's folder was emptied, deleted or replaced by a file. Nothing is changed until the folder is back.</summary>
    Halted,

    /// <summary>No git on this computer: a repository is synchronized as plain files, its history is not exchanged.</summary>
    GitMissing,

    /// <summary>The history exchange failed (git's message in the detail); it is tried again.</summary>
    History,

    /// <summary>A ref changed on both sides (<see cref="FolderProblem.Ref" />): nothing moves until it is resolved.</summary>
    Diverged,

    /// <summary>A rebase, merge, cherry-pick or revert is open on one side: the history waits for it.</summary>
    HistoryWaits
}
