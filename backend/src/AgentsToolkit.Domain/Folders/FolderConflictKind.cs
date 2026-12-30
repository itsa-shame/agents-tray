namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     The shape of a conflict (docs/remote-agents/measurements/s4-s5-folders.md). An edit on one side against a deletion
///     on the other is no conflict: the edit wins and the deleted side gets the file back.
/// </summary>
public enum FolderConflictKind
{
    /// <summary>A file both sides changed since the last pass.</summary>
    BothChanged,

    /// <summary>A path both sides made, with different contents.</summary>
    BothCreated,

    /// <summary>A file on one side, a folder (or a link) on the other.</summary>
    KindsDiffer,

    Other
}
