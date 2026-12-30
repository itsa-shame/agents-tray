using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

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
