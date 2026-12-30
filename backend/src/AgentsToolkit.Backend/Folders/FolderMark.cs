using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     What a mapping last did: when a pass last moved files and from which side, when an exchange last moved a ref and
///     from which side. Null where it has not happened since the mapping was made (or the marks were lost).
/// </summary>
internal sealed record FolderMark(
    DateTimeOffset? SyncedAt,
    FolderSource? SyncedFrom,
    DateTimeOffset? HistoryMovedAt,
    FolderSource? HistoryMovedFrom)
{
    public static FolderMark None { get; } = new(null, null, null, null);
}
