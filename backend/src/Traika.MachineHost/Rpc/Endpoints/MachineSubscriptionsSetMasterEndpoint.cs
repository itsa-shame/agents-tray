using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.setMaster</c>: <see cref="IMachineSubscriptions" />'s SetMasterAsync.</summary>
internal sealed class MachineSubscriptionsSetMasterEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsSetMaster;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetMasterAsync(parameters.Get<string>("id"));
    }
}
