namespace AgentsToolkit.Domain.Folders;

/// <summary>What a path is on one side of a conflict.</summary>
public enum FolderEntryKind
{
    /// <summary>Nothing there (deleted, or never made).</summary>
    Missing,
    File,
    Directory,
    Symlink,

    /// <summary>Something the synchronization does not carry (a device, a socket, an unreadable entry).</summary>
    Other
}
