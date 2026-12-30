using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Memory.Endpoints;

/// <summary><c>memory.importPreview</c>: <see cref="IMemoryApi" />'s ImportPreviewAsync.</summary>
internal sealed class MemoryImportPreviewEndpoint(IMemoryApi memory) : RpcEndpoint<IReadOnlyList<MemoryImportGroup>>
{
    public override string Method => BackendProtocol.MemoryImportPreview;

    protected override Task<IReadOnlyList<MemoryImportGroup>> ExecuteAsync(RpcParams parameters,
        CancellationToken cancel)
    {
        return memory.ImportPreviewAsync(cancel);
    }
}
