using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Client.Api;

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

    internal void OnChanged(ToolkitInfo info)
    {
        Changed?.Invoke(this, info);
    }
}
