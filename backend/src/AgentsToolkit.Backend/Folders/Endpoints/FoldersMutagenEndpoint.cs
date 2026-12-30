using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Folders.Endpoints;

/// <summary><c>folders.mutagen</c>: <see cref="IFoldersApi" />'s MutagenAsync.</summary>
internal sealed class FoldersMutagenEndpoint(IFoldersApi folders) : RpcEndpoint<MutagenInfo>
{
    public override string Method => BackendProtocol.FoldersMutagen;

    protected override Task<MutagenInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.MutagenAsync(cancel);
    }
}
