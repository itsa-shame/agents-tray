using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

/// <summary><c>memory.setEnabled</c>: <see cref="IMemoryApi" />'s SetEnabledAsync.</summary>
internal sealed class MemorySetEnabledEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemorySetEnabled;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.SetEnabledAsync(parameters.Get<bool>("enabled"), cancel);
    }
}
