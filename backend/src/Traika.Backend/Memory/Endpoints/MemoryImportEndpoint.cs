using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Memory.Endpoints;

/// <summary><c>memory.import</c>: <see cref="IMemoryApi" />'s ImportAsync.</summary>
internal sealed class MemoryImportEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryImportResult>
{
    public override string Method => BackendProtocol.MemoryImport;

    protected override Task<MemoryImportResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.ImportAsync(parameters.Get<List<MemoryImportChoice>>("choices"), cancel);
    }
}
