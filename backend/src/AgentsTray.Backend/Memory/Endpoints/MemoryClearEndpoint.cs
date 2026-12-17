using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

/// <summary><c>memory.clear</c>: <see cref="IMemoryApi" />'s ClearAsync.</summary>
internal sealed class MemoryClearEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemoryClear;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.ClearAsync(cancel);
    }
}
