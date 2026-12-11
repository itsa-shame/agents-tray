using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Folders;
using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The folder mappings of a desktop's backend (docs/protocol/methods.md, Folders) over <see cref="FolderSync" />; a
///     backend without it (a screenshot run) has none and refuses changes. The copies' methods are a server's: refused here.
/// </summary>
internal sealed class FoldersApi(FolderSync? folders) : IFoldersApi
{
    public event EventHandler<FoldersChange>? Changed
    {
        add
        {
            if (folders is not null) folders.Changed += value;
        }
        remove
        {
            if (folders is not null) folders.Changed -= value;
        }
    }

    public Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default)
    {
        return Task.FromResult(folders?.States ?? []);
    }

    public Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().MapAsync(machineId, folder, answers, cancel));
    }

    public Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().UnmapAsync(machineId, folder, deleteCopy, cancel));
    }

    public Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().SetIgnoresAsync(machineId, folder, ignores, cancel));
    }

    public Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel = default)
    {
        if ((resolution.Path is null) == (resolution.Ref is null))
            return Task.FromException<FolderState>(new BackendException(BackendErrorCode.InvalidArgument,
                "A resolution names a path or a ref."));

        return BackendErrors.RunAsync(() => Sync().ResolveAsync(machineId, folder, resolution, cancel));
    }

    public Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().ExchangeAsync(machineId, folder, cancel));
    }

    public Task<string> PrepareCopyAsync(string name, CopySetup setup, CancellationToken cancel = default)
    {
        return ServerOnly<string>();
    }

    public Task<CopyRefs> CopyRefsAsync(string name, CancellationToken cancel = default)
    {
        return ServerOnly<CopyRefs>();
    }

    public Task<RefMovesOutcome> MoveCopyRefsAsync(string name, IReadOnlyList<RefMove> moves,
        CancellationToken cancel = default)
    {
        return ServerOnly<RefMovesOutcome>();
    }

    public Task<string> SetAsideInCopyAsync(string name, string path, CancellationToken cancel = default)
    {
        return ServerOnly<string>();
    }

    public Task RemoveCopyAsync(string name, CancellationToken cancel = default)
    {
        return ServerOnly<bool>();
    }

    private FolderSync Sync()
    {
        return folders ?? throw new BackendException(BackendErrorCode.Unsupported, "This backend keeps no folder mappings.");
    }

    private static Task<T> ServerOnly<T>()
    {
        return Task.FromException<T>(new BackendException(BackendErrorCode.Unsupported,
            "A server's copies are kept by that server's backend."));
    }
}
