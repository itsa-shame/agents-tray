using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Folders.Endpoints;

/// <summary><c>folders.list</c>: <see cref="IFoldersApi" />'s ListAsync.</summary>
internal sealed class FoldersListEndpoint(IFoldersApi folders) : RpcEndpoint<IReadOnlyList<FolderState>>
{
    public override string Method => BackendProtocol.FoldersList;

    protected override Task<IReadOnlyList<FolderState>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.ListAsync(cancel);
    }
}
