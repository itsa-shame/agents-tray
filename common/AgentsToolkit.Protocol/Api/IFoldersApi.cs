using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Protocol.Api;

/// <summary>
///     Folder mappings (docs/remote-agents/PLAN.md, Folders): a local folder and its copy on a server, the files kept in
///     step by Mutagen and the history by git. A mapping is made by a launch there or here (<see cref="MapAsync" />: a
///     review first, then the answers), its state comes as <see cref="Changed" />. What the local backend asks of a
///     server about its copies is the machine protocol's (<c>machine.copies.*</c>), not a client's.
/// </summary>
public interface IFoldersApi
{
    /// <summary>A mapping's state changed (<c>folders.changed</c>): every mapping as <see cref="ListAsync" /> gives it.</summary>
    event EventHandler<FoldersChange>? Changed;

    /// <summary>Every mapping, by machine, then local folder.</summary>
    Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default);

    /// <summary>
    ///     Mutagen as this computer has it: its version, whether it is downloaded, its daemon and the daemon's sessions.
    ///     Read when asked (a settings page shows it); nothing is started or changed.
    /// </summary>
    Task<MutagenInfo> MutagenAsync(CancellationToken cancel = default);

    /// <summary>
    ///     Without <paramref name="answers" />: the review of a new mapping (or the mapping, when there is one). With them:
    ///     the mapping stored and its first pass started.
    /// </summary>
    Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel = default);

    /// <summary>
    ///     Ends a mapping: its synchronization stops and it is forgotten here. The copy on the server is deleted when
    ///     <paramref name="deleteCopy" />, else kept; the local folder is never touched.
    /// </summary>
    Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel = default);

    /// <summary>The mapping's own patterns replaced; the running synchronization takes them up.</summary>
    Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel = default);

    /// <summary>One conflict or diverged ref resolved: one side kept, the other's version moved aside.</summary>
    Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel = default);

    /// <summary>The history exchanged now (after a flush of the files), rather than at the next round.</summary>
    Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel = default);
}
