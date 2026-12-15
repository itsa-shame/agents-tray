using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.syncPreview</c>: <see cref="ISubscriptionsApi" />'s SyncPreviewAsync.</summary>
internal sealed class SubscriptionsSyncPreviewEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<SyncReport>
{
    public override string Method => BackendProtocol.SubscriptionsSyncPreview;

    protected override Task<SyncReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SyncPreviewAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<SyncDirection>("direction"), parameters.Optional<List<SeedItem>>("items"));
    }
}
