using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Folders.Endpoints;

/// <summary><c>folders.setIgnores</c>: <see cref="IFoldersApi" />'s SetIgnoresAsync.</summary>
internal sealed class FoldersSetIgnoresEndpoint(IFoldersApi folders) : RpcEndpoint<FolderState>
{
    public override string Method => BackendProtocol.FoldersSetIgnores;

    protected override Task<FolderState> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.SetIgnoresAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"),
            parameters.Optional<List<string>>("ignores") ?? [], cancel);
    }
}
