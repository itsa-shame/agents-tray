using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     The synchronization of a local folder with its copy on a server (docs/remote-agents/PLAN.md, Folders): a launch
///     there waits for the mapping's first pass before the agent starts (Launching, step 2), and a folder without a mapping
///     is answered with its review first.
/// </summary>
public interface IFolderSync
{
    /// <summary>
    ///     The folder's mapping to that server once its first pass (and, for a repository, its first history exchange) is
    ///     done; null when the folder has no mapping there.
    /// </summary>
    /// <exception cref="Protocol.BackendException">
    ///     The copy cannot be brought in step (Mutagen's or the download's failure), or the server is not connected.
    /// </exception>
    Task<FolderMapping?> ReadyAsync(string machineId, string localFolder, CancellationToken cancel);

    /// <summary>What a mapping of the folder would do (<c>folders.map</c> without answers).</summary>
    Task<FolderReview> ReviewAsync(string machineId, string localFolder, CancellationToken cancel);

    /// <summary>
    ///     A launch that waited for the folder's first copy was cancelled: while that copy has not ended, the mapping goes
    ///     (its synchronization stops, the part copied stays on the server); a mapping whose first copy ended stays. False
    ///     when nothing went.
    /// </summary>
    Task<bool> DropUnfinishedAsync(string machineId, string localFolder);
}
