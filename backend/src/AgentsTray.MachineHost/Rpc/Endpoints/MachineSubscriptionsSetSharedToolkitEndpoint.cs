using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.setSharedToolkit</c>: <see cref="IMachineSubscriptions" />'s SetSharedToolkitAsync.</summary>
internal sealed class MachineSubscriptionsSetSharedToolkitEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsSetSharedToolkit;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetSharedToolkitAsync(parameters.Get<string>("id"), parameters.Get<bool>("connected"));
    }
}
