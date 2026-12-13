using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Folders.Endpoints;

/// <summary><c>folders.unmap</c>: <see cref="IFoldersApi" />'s UnmapAsync.</summary>
internal sealed class FoldersUnmapEndpoint(IFoldersApi folders) : RpcEndpoint
{
    public override string Method => BackendProtocol.FoldersUnmap;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.UnmapAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"),
            parameters.Optional<bool>("deleteCopy"), cancel);
    }
}
