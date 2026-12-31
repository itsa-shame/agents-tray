using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Folders.Endpoints;

/// <summary><c>folders.mutagen</c>: <see cref="IFoldersApi" />'s MutagenAsync.</summary>
internal sealed class FoldersMutagenEndpoint(IFoldersApi folders) : RpcEndpoint<MutagenInfo>
{
    public override string Method => BackendProtocol.FoldersMutagen;

    protected override Task<MutagenInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.MutagenAsync(cancel);
    }
}
