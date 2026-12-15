using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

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
