using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Memory.Endpoints;

/// <summary><c>memory.savePage</c>: <see cref="IMemoryApi" />'s SavePageAsync.</summary>
internal sealed class MemorySavePageEndpoint(IMemoryApi memory) : RpcEndpoint<MemorySaveOutcome>
{
    public override string Method => BackendProtocol.MemorySavePage;

    protected override Task<MemorySaveOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.SavePageAsync(parameters.Get<string>("workspace"), parameters.Get<string>("project"),
            parameters.Get<string>("path"), parameters.Get<string>("versionId"), parameters.Get<string>("body"), cancel);
    }
}
