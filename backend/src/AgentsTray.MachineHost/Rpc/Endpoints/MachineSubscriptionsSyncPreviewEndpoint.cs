using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.syncPreview</c>: <see cref="IMachineSubscriptions" />'s SyncPreviewAsync.</summary>
internal sealed class MachineSubscriptionsSyncPreviewEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<SyncReport>
{
    public override string Method => MachineProtocol.SubscriptionsSyncPreview;

    protected override Task<SyncReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SyncPreviewAsync(parameters.Get<string>("id"), parameters.Get<SyncDirection>("direction"),
            parameters.Optional<List<SeedItem>>("items"));
    }
}
