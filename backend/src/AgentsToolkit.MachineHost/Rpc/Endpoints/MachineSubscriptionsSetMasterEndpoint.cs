using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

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
