using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Folders.Endpoints;

/// <summary><c>folders.exchange</c>: <see cref="IFoldersApi" />'s ExchangeAsync.</summary>
internal sealed class FoldersExchangeEndpoint(IFoldersApi folders) : RpcEndpoint<FolderState>
{
    public override string Method => BackendProtocol.FoldersExchange;

    protected override Task<FolderState> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return folders.ExchangeAsync(parameters.Get<string>("machineId"), parameters.Get<string>("folder"), cancel);
    }
}
