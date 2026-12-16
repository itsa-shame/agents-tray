using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Memory.Endpoints;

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
