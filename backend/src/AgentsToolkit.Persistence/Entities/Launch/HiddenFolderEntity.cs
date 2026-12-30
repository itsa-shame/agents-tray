using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>hidden_folders: a folder left out of "New agent in" (<see cref="HiddenFolders" />), by folder.</summary>
internal sealed class HiddenFolderEntity
{
    public required string Folder { get; set; }

    /// <summary>The folder; null for one that is not a full path.</summary>
    public HiddenFolder? ToHiddenFolder()
    {
        return ValueChecks.FullPath(Folder) is { } folder ? new HiddenFolder(folder) : null;
    }

    public static HiddenFolderEntity From(HiddenFolder folder)
    {
        return new HiddenFolderEntity { Folder = folder.Folder };
    }
}
