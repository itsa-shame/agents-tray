using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Client.Api;

internal sealed class RemoteMemoryApi(RemoteBackend backend) : IMemoryApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<MemoryInfo>? Changed;

    public Task<MemoryInfo> InfoAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemoryInfo, null, cancel);
    }

    public Task<MemoryInfo> SetEnabledAsync(bool enabled, CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemorySetEnabled, RpcArgs.Of("enabled", enabled), cancel);
    }

    public Task<MemoryInfo> ClearAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryInfo>(BackendProtocol.MemoryClear, null, cancel);
    }

    public Task<IReadOnlyList<MemoryImportGroup>> ImportPreviewAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<MemoryImportGroup>>(BackendProtocol.MemoryImportPreview, null, cancel);
    }

    public Task<MemoryImportResult> ImportAsync(IReadOnlyCollection<MemoryImportChoice> choices,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<MemoryImportResult>(BackendProtocol.MemoryImport, RpcArgs.Of("choices", choices), cancel);
    }

    internal void OnChanged(MemoryInfo info)
    {
        Changed?.Invoke(this, info);
    }
}
