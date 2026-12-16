using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.subscriptions.transferPreview</c>: <see cref="IMachineSubscriptions" />'s TransferPreviewAsync.
/// </summary>
internal sealed class MachineSubscriptionsTransferPreviewEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<TransferReport>
{
    public override string Method => MachineProtocol.SubscriptionsTransferPreview;

    protected override Task<TransferReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.TransferPreviewAsync(parameters.Optional<string>("id"), parameters.Get<AgentKind>("agent"),
            parameters.Get<List<string>>("sources"), parameters.Get<List<TransferKind>>("kinds"));
    }
}
