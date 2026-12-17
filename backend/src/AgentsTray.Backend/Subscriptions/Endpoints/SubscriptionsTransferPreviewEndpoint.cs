using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.transferPreview</c>: <see cref="ISubscriptionsApi" />'s TransferPreviewAsync.</summary>
internal sealed class SubscriptionsTransferPreviewEndpoint(ISubscriptionsApi subscriptions)
    : RpcEndpoint<TransferReport>
{
    public override string Method => BackendProtocol.SubscriptionsTransferPreview;

    protected override Task<TransferReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.TransferPreviewAsync(MachineParameter.Of(parameters), parameters.Optional<string>("id"),
            parameters.Get<AgentKind>("agent"), parameters.Get<List<string>>("sources"),
            parameters.Get<List<TransferKind>>("kinds"));
    }
}
