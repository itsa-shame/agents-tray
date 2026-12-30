using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Memory.Endpoints;

/// <summary><c>memory.import</c>: <see cref="IMemoryApi" />'s ImportAsync.</summary>
internal sealed class MemoryImportEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryImportResult>
{
    public override string Method => BackendProtocol.MemoryImport;

    protected override Task<MemoryImportResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.ImportAsync(parameters.Get<List<MemoryImportChoice>>("choices"), cancel);
    }
}
