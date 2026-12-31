using Traika.Backend.Rpc;
using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.remove</c>: <see cref="ISubscriptionsApi" />'s RemoveAsync.</summary>
internal sealed class SubscriptionsRemoveEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsRemove;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.RemoveAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"));
    }
}
