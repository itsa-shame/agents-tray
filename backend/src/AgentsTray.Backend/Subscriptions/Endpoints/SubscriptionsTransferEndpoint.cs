using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.transfer</c>: <see cref="ISubscriptionsApi" />'s TransferAsync.</summary>
internal sealed class SubscriptionsTransferEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<TransferReport>
{
    public override string Method => BackendProtocol.SubscriptionsTransfer;

    protected override Task<TransferReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.TransferAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<List<string>>("sources"), parameters.Get<List<TransferKind>>("kinds"));
    }
}
