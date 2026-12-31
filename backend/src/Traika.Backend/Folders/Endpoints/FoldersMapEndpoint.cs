using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Folders.Endpoints;

/// <summary><c>folders.map</c>: <see cref="IFoldersApi" />'s MapAsync.</summary>
internal sealed class FoldersMapEndpoint(IFoldersApi folders) : RpcEndpoint<FolderMapOutcome>
{
    public override string Method => BackendProtocol.FoldersMap;

    protected override Task<FolderMapOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.MapAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"),
            parameters.Optional<FolderAnswers>("answers"), cancel);
    }
}
