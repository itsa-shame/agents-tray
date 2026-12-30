namespace AgentsToolkit.Domain.Accounts;

/// <summary>What a sync with the master changes (a preview) or changed (done).</summary>
/// <param name="Changes">Every change, by item in the agent's order, then by path.</param>
/// <param name="BackupFolder">
///     Where the replaced and removed files were copied first; null for a preview and when nothing was replaced or
///     removed.
/// </param>
public sealed record SyncReport(IReadOnlyList<SyncChange> Changes, string? BackupFolder)
{
    /// <summary>Every item of the agent, in its order: what a sync form offers to tick (not only those compared).</summary>
    public IReadOnlyList<SeedItem> Items { get; init; } = [];
}
