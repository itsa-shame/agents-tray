using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.transfer</c>: <see cref="IMachineSubscriptions" />'s TransferAsync.</summary>
internal sealed class MachineSubscriptionsTransferEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<TransferReport>
{
    public override string Method => MachineProtocol.SubscriptionsTransfer;

    protected override Task<TransferReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.TransferAsync(parameters.Get<string>("id"), parameters.Get<List<string>>("sources"),
            parameters.Get<List<TransferKind>>("kinds"));
    }
}
