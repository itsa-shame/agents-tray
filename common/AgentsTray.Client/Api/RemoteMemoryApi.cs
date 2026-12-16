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

    internal void OnChanged(MemoryInfo info)
    {
        Changed?.Invoke(this, info);
    }
}
