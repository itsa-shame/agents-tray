using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Memory.Endpoints;

/// <summary><c>memory.pages</c>: <see cref="IMemoryApi" />'s PagesAsync.</summary>
internal sealed class MemoryPagesEndpoint(IMemoryApi memory) : RpcEndpoint<IReadOnlyList<MemoryPageInfo>>
{
    public override string Method => BackendProtocol.MemoryPages;

    protected override Task<IReadOnlyList<MemoryPageInfo>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.PagesAsync(parameters.Optional<string>("query"), cancel);
    }
}
