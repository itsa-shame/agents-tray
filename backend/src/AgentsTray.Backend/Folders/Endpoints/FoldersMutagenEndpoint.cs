using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Folders.Endpoints;

/// <summary><c>folders.mutagen</c>: <see cref="IFoldersApi" />'s MutagenAsync.</summary>
internal sealed class FoldersMutagenEndpoint(IFoldersApi folders) : RpcEndpoint<MutagenInfo>
{
    public override string Method => BackendProtocol.FoldersMutagen;

    protected override Task<MutagenInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.MutagenAsync(cancel);
    }
}
