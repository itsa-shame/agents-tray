using AgentsTray.Domain.Folders;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     Folder mappings (docs/remote-agents/PLAN.md, Folders): a local folder and its copy on a server, the files kept in
///     step by Mutagen and the history by git. A mapping is made by a launch there or here (<see cref="MapAsync" />: a
///     review first, then the answers), its state comes as <see cref="Changed" />. The last group is what the local
///     backend asks of a server's backend about its copies; clients never call those, and a desktop backend refuses them.
/// </summary>
public interface IFoldersApi
{
    /// <summary>A mapping's state changed (<c>folders.changed</c>): every mapping as <see cref="ListAsync" /> gives it.</summary>
    event EventHandler<FoldersChange>? Changed;

    /// <summary>Every mapping, by machine, then local folder.</summary>
    Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default);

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

    /// <summary>A server's backend: the copy made when missing and set up (git, line endings, identity); its full path.</summary>
    Task<string> PrepareCopyAsync(string name, CopySetup setup, CancellationToken cancel = default);

    /// <summary>A server's backend: the copy's refs, and what is open there.</summary>
    Task<CopyRefs> CopyRefsAsync(string name, CancellationToken cancel = default);

    /// <summary>
    ///     A server's backend: the copy's refs moved, each guarded by its old value; the checked-out branch's index reset;
    ///     then the executable bit given to the files git records as executable.
    /// </summary>
    Task<RefMovesOutcome> MoveCopyRefsAsync(string name, IReadOnlyList<RefMove> moves, CancellationToken cancel = default);

    /// <summary>A server's backend: a path of the copy moved aside (a conflict kept as this computer's); where it went.</summary>
    Task<string> SetAsideInCopyAsync(string name, string path, CancellationToken cancel = default);

    /// <summary>A server's backend: the copy deleted.</summary>
    Task RemoveCopyAsync(string name, CancellationToken cancel = default);
}
