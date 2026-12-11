using AgentsTray.Backend.Errors;
using AgentsTray.Core.Services.FolderSync.Copies;
using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The folders API of a server-mode backend (docs/protocol/methods.md, "A server's copies"): the copies of local
///     folders, for the local backend's history exchange and conflicts. A server keeps no mappings of its own: the clients'
///     methods are refused as <see cref="BackendErrorCode.Unsupported" />.
/// </summary>
internal sealed class ServerFoldersApi(ServerCopies copies) : IFoldersApi
{
    public event EventHandler<FoldersChange>? Changed
    {
        add { }
        remove { }
    }

    public Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default)
    {
        return Task.FromResult<IReadOnlyList<FolderState>>([]);
    }

    public Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel = default)
    {
        return NotHere<FolderMapOutcome>();
    }

    public Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel = default)
    {
        return NotHere<bool>();
    }

    public Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel = default)
    {
        return NotHere<FolderState>();
    }

    public Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel = default)
    {
        return NotHere<FolderState>();
    }

    public Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel = default)
    {
        return NotHere<FolderState>();
    }

    public Task<string> PrepareCopyAsync(string name, CopySetup setup, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => copies.Prepare(name, setup), cancel);
    }

    public Task<CopyRefs> CopyRefsAsync(string name, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => copies.Refs(name), cancel);
    }

    public Task<RefMovesOutcome> MoveCopyRefsAsync(string name, IReadOnlyList<RefMove> moves,
        CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => copies.Move(name, moves), cancel);
    }

    public Task<string> SetAsideInCopyAsync(string name, string path, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => copies.SetAsideInCopy(name, path), cancel);
    }

    public Task RemoveCopyAsync(string name, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() =>
        {
            copies.Remove(name);
            return true;
        }, cancel);
    }

    private static Task<T> NotHere<T>()
    {
        return Task.FromException<T>(new BackendException(BackendErrorCode.Unsupported,
            "A server keeps no folder mappings: the local backend does."));
    }
}
