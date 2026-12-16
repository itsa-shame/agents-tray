using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

/// <summary><c>memory.info</c>: <see cref="IMemoryApi" />'s InfoAsync.</summary>
internal sealed class MemoryInfoEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemoryInfo;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.InfoAsync(cancel);
    }
}
