using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

/// <summary><c>memory.pageDiff</c>: <see cref="IMemoryApi" />'s PageDiffAsync.</summary>
internal sealed class MemoryPageDiffEndpoint(IMemoryApi memory) : RpcEndpoint<IReadOnlyList<MemoryDiffLine>>
{
    public override string Method => BackendProtocol.MemoryPageDiff;

    protected override Task<IReadOnlyList<MemoryDiffLine>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.PageDiffAsync(parameters.Get<string>("workspace"), parameters.Get<string>("project"),
            parameters.Get<string>("path"), parameters.Get<string>("versionId"), cancel);
    }
}
