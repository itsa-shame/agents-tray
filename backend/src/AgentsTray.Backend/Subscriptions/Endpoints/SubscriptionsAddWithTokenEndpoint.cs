using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.addWithToken</c>: <see cref="ISubscriptionsApi" />'s AddWithTokenAsync.</summary>
internal sealed class SubscriptionsAddWithTokenEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsAddWithToken;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.AddWithTokenAsync(MachineParameter.Of(parameters), parameters.Get<string>("name"),
            parameters.Get<string>("token"));
    }
}
