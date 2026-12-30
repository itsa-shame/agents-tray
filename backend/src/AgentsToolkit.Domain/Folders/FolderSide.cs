namespace AgentsToolkit.Domain.Folders;

/// <summary>One side of a conflict: what its path is there now.</summary>
public sealed record FolderSide(FolderEntryKind Kind)
{
    /// <summary>A file's content hash as the synchronization computed it (hex); null for anything but a file.</summary>
    public string? Digest { get; init; }

    /// <summary>A file with the executable bit (where the side's file system keeps one).</summary>
    public bool Executable { get; init; }
}
