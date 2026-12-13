using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.rename</c>: <see cref="IMachineSubscriptions" />'s RenameAsync.</summary>
internal sealed class MachineSubscriptionsRenameEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsRename;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.RenameAsync(parameters.Get<string>("id"), parameters.Get<string>("name"));
    }
}
