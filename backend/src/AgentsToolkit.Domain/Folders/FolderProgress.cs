namespace AgentsToolkit.Domain.Folders;

/// <summary>How far a download or a pass has come: files and bytes so far, and of how many when that is known.</summary>
public sealed record FolderProgress(long Files, long Bytes)
{
    public long? TotalFiles { get; init; }

    public long? TotalBytes { get; init; }
}
