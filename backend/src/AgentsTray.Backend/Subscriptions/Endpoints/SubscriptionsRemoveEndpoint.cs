using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.remove</c>: <see cref="ISubscriptionsApi" />'s RemoveAsync.</summary>
internal sealed class SubscriptionsRemoveEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsRemove;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.RemoveAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"));
    }
}
