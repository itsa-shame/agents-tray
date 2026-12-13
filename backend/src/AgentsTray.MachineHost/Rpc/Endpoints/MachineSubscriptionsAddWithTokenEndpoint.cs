using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.subscriptions.addWithToken</c>: <see cref="IMachineSubscriptions" />'s AddWithTokenAsync.
/// </summary>
internal sealed class MachineSubscriptionsAddWithTokenEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsAddWithToken;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.AddWithTokenAsync(parameters.Get<string>("name"), parameters.Get<string>("token"));
    }
}
