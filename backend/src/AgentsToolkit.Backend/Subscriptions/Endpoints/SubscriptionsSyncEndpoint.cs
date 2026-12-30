using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.sync</c>: <see cref="ISubscriptionsApi" />'s SyncAsync.</summary>
internal sealed class SubscriptionsSyncEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<SyncReport>
{
    public override string Method => BackendProtocol.SubscriptionsSync;

    protected override Task<SyncReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SyncAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<SyncDirection>("direction"), parameters.Optional<List<SeedItem>>("items"));
    }
}
