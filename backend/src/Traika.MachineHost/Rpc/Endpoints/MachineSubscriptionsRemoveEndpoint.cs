using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
