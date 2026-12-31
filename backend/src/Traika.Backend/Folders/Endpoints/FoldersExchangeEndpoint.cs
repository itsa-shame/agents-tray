using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Folders.Endpoints;

/// <summary><c>folders.exchange</c>: <see cref="IFoldersApi" />'s ExchangeAsync.</summary>
internal sealed class FoldersExchangeEndpoint(IFoldersApi folders) : RpcEndpoint<FolderState>
{
    public override string Method => BackendProtocol.FoldersExchange;

    protected override Task<FolderState> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.ExchangeAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"), cancel);
    }
}
