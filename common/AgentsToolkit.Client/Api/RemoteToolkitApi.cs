using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client.Api;

internal sealed class RemoteToolkitApi(RemoteBackend backend) : IToolkitApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<ToolkitInfo>? Changed;

    public Task<ToolkitInfo> InfoAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitInfo>(BackendProtocol.ToolkitInfo, null, cancel);
    }

    public Task<ToolkitPreviewInfo> MergePreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices, CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitPreviewInfo>(BackendProtocol.ToolkitMergePreview,
            RpcArgs.Of("machineId", machineId, "joining", joining, "choices", choices), cancel);
    }

    public Task<ToolkitMergeResult> EnableAsync(IReadOnlyDictionary<string, string> choices,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitMergeResult>(BackendProtocol.ToolkitEnable, RpcArgs.Of("choices", choices), cancel);
    }

    public Task<ToolkitInfo> DisableAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitInfo>(BackendProtocol.ToolkitDisable, null, cancel);
    }

    public Task<ToolkitInfo> ResolveAsync(IReadOnlyDictionary<string, string> choices, CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitInfo>(BackendProtocol.ToolkitResolve, RpcArgs.Of("choices", choices), cancel);
    }

    public Task<ToolkitHistoryPageInfo> HistoryAsync(string? before, int limit, string? key,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitHistoryPageInfo>(BackendProtocol.ToolkitHistory,
            RpcArgs.Of("before", before, "limit", limit, "key", key), cancel);
    }

    public Task<ToolkitChangeInfo> ChangeAsync(string id, CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitChangeInfo>(BackendProtocol.ToolkitChange, RpcArgs.Of("id", id), cancel);
    }

    public Task<ToolkitInfo> RestoreAsync(string id, string key, CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitInfo>(BackendProtocol.ToolkitRestore, RpcArgs.Of("id", id, "key", key), cancel);
    }

    public Task<ToolkitUndoResult> UndoAsync(string id, CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitUndoResult>(BackendProtocol.ToolkitUndo, RpcArgs.Of("id", id), cancel);
    }

    public Task<ToolkitInfo> ClearHistoryAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<ToolkitInfo>(BackendProtocol.ToolkitClearHistory, null, cancel);
    }

    internal void OnChanged(ToolkitInfo info)
    {
        Changed?.Invoke(this, info);
    }
}
