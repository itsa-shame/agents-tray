namespace AgentsToolkit.Domain.Accounts;

/// <summary>What a sync does to one file (or value) of the target.</summary>
public enum SyncChangeKind
{
    /// <summary>The source has it, the target not yet.</summary>
    Added,

    /// <summary>Both have it, with different contents: the source's replaces the target's.</summary>
    Replaced,

    /// <summary>Only the target has it: a mirror removes it.</summary>
    Removed
}
