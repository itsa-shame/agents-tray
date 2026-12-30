using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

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
