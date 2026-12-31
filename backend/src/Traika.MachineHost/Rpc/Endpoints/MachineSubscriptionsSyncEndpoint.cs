using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.sync</c>: <see cref="IMachineSubscriptions" />'s SyncAsync.</summary>
internal sealed class MachineSubscriptionsSyncEndpoint(IMachineSubscriptions subscriptions) : RpcEndpoint<SyncReport>
{
    public override string Method => MachineProtocol.SubscriptionsSync;

    protected override Task<SyncReport> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SyncAsync(parameters.Get<string>("id"), parameters.Get<SyncDirection>("direction"),
            parameters.Optional<List<SeedItem>>("items"));
    }
}
