namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     What a folder mapping's synchronization is doing (docs/protocol/README.md, Folders). A client words it with the
///     state's conflicts and problems: a problem first, then conflicts, then this.
/// </summary>
public enum FolderActivity
{
    /// <summary>Not synchronizing yet: <see cref="FolderState.Preparing" /> says what it waits for.</summary>
    Preparing,

    /// <summary>The first pass: the copy is being filled (<see cref="FolderState.Progress" />); a launch waits for it.</summary>
    FirstPass,

    /// <summary>Both sides hold the same files (but the ignored ones and the conflicts).</summary>
    InStep,

    /// <summary>A change is on its way, after the first pass.</summary>
    Syncing,

    /// <summary>The server cannot be reached: changes wait on each side and go once it can.</summary>
    Paused,

    /// <summary>Nothing runs for this mapping (a problem says why).</summary>
    Stopped
}
