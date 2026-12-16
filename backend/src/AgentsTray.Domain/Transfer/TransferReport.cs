namespace AgentsTray.Domain.Transfer;

/// <summary>
///     What a transfer between subscriptions would write (a preview) or wrote: every entry by kind, then name, and where
///     what it replaced was copied first.
/// </summary>
/// <param name="BackupFolder">The folder holding what was replaced; null for a preview and when nothing was.</param>
public sealed record TransferReport(IReadOnlyList<TransferChange> Changes, string? BackupFolder)
{
    public bool Equals(TransferReport? other)
    {
        return other is not null && BackupFolder == other.BackupFolder && Changes.SequenceEqual(other.Changes);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(BackupFolder, Changes.Count);
    }
}
