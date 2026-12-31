using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Folders.Endpoints;

/// <summary><c>folders.resolve</c>: <see cref="IFoldersApi" />'s ResolveAsync.</summary>
internal sealed class FoldersResolveEndpoint(IFoldersApi folders) : RpcEndpoint<FolderState>
{
    public override string Method => BackendProtocol.FoldersResolve;

    protected override Task<FolderState> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.ResolveAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"),
            parameters.Get<FolderResolution>("resolution"), cancel);
    }
}
