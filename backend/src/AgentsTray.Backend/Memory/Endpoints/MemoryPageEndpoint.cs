using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

/// <summary><c>memory.page</c>: <see cref="IMemoryApi" />'s PageAsync.</summary>
internal sealed class MemoryPageEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryPageText>
{
    public override string Method => BackendProtocol.MemoryPage;

    protected override Task<MemoryPageText> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.PageAsync(parameters.Get<string>("workspace"), parameters.Get<string>("project"),
            parameters.Get<string>("path"), cancel);
    }
}
