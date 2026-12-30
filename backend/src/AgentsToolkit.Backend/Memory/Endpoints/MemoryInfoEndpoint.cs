using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Memory.Endpoints;

/// <summary><c>memory.info</c>: <see cref="IMemoryApi" />'s InfoAsync.</summary>
internal sealed class MemoryInfoEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemoryInfo;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.InfoAsync(cancel);
    }
}
