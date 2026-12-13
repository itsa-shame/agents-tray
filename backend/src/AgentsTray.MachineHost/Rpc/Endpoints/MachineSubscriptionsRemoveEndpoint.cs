using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.remove</c>: <see cref="IMachineSubscriptions" />'s RemoveAsync.</summary>
internal sealed class MachineSubscriptionsRemoveEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsRemove;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.RemoveAsync(parameters.Get<string>("id"));
    }
}
