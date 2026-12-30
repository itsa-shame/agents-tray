using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client.Api;

internal sealed class RemoteFoldersApi(RemoteBackend backend) : IFoldersApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<FoldersChange>? Changed;

    public Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<FolderState>>(BackendProtocol.FoldersList, null, cancel);
    }

    public Task<MutagenInfo> MutagenAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<MutagenInfo>(BackendProtocol.FoldersMutagen, null, cancel);
    }

    public Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<FolderMapOutcome>(BackendProtocol.FoldersMap,
            RpcArgs.Of("machineId", machineId, "folder", folder, "answers", answers), cancel);
    }

    public Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel = default)
    {
        return backend.CallAsync(BackendProtocol.FoldersUnmap,
            RpcArgs.Of("machineId", machineId, "folder", folder, "deleteCopy", deleteCopy), cancel);
    }

    public Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<FolderState>(BackendProtocol.FoldersSetIgnores,
            RpcArgs.Of("machineId", machineId, "folder", folder, "ignores", ignores), cancel);
    }

    public Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<FolderState>(BackendProtocol.FoldersResolve,
            RpcArgs.Of("machineId", machineId, "folder", folder, "resolution", resolution), cancel);
    }

    public Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel = default)
    {
        return backend.CallAsync<FolderState>(BackendProtocol.FoldersExchange,
            RpcArgs.Of("machineId", machineId, "folder", folder), cancel);
    }

    internal void OnChanged(FoldersChange change)
    {
        Changed?.Invoke(this, change);
    }
}
