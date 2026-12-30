using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Entities.History;

/// <summary>
///     history_folders: a project folder the session history pins or hides; a folder is one or the other. Pinned folders
///     keep their order by <see cref="Position" />.
/// </summary>
internal sealed class HistoryFolderEntity : IPositionedEntity
{
    public required string Folder { get; set; }

    /// <summary><see cref="PinnedKind" /> or <see cref="HiddenKind" /> (a check constraint).</summary>
    public required string Kind { get; set; }

    public int Position { get; set; }

    public const string PinnedKind = "pinned";

    public const string HiddenKind = "hidden";

    /// <summary>The folder; null for an unknown kind or a folder that is not a full path.</summary>
    public HistoryFolder? ToHistoryFolder()
    {
        HistoryFolderKind? kind = Kind switch
        {
            PinnedKind => HistoryFolderKind.Pinned,
            HiddenKind => HistoryFolderKind.Hidden,
            _ => null
        };
        return kind is { } known && ValueChecks.FullPath(Folder) is { } folder ? new HistoryFolder(folder, known) : null;
    }

    public static HistoryFolderEntity From(HistoryFolder folder)
    {
        return new HistoryFolderEntity
        {
            Folder = folder.Folder,
            Kind = folder.Kind == HistoryFolderKind.Pinned ? PinnedKind : HiddenKind
        };
    }
}
