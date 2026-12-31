using Traika.Backend.Rpc;
using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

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
