namespace AgentsToolkit.Domain.Folders;

/// <summary>Why <c>folders.map</c> made no mapping.</summary>
public enum FolderRefusal
{
    /// <summary>The local folder is not there.</summary>
    FolderMissing,

    /// <summary>The working tree has CRLF endings and the answers chose nothing for them.</summary>
    LineEndingsNeeded,

    /// <summary>The switch to LF was chosen while the working tree has uncommitted changes.</summary>
    UncommittedChanges,

    /// <summary>A pattern is not one the synchronization reads (the detail names it).</summary>
    InvalidIgnore,

    /// <summary>Git failed in the local repository (its message in the detail).</summary>
    GitFailed
}
