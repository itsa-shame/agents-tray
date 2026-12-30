using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Memory.Endpoints;

/// <summary><c>memory.setEnabled</c>: <see cref="IMemoryApi" />'s SetEnabledAsync.</summary>
internal sealed class MemorySetEnabledEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemorySetEnabled;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.SetEnabledAsync(parameters.Get<bool>("enabled"), cancel);
    }
}
