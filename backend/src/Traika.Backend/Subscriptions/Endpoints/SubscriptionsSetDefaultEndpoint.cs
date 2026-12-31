using Traika.Backend.Rpc;
using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.setDefault</c>: <see cref="ISubscriptionsApi" />'s SetDefaultAsync.</summary>
internal sealed class SubscriptionsSetDefaultEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsSetDefault;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetDefaultAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"));
    }
}
