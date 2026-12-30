using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.subscriptions.setSharedMemory</c>: <see cref="IMachineSubscriptions" />'s SetSharedMemoryAsync.</summary>
internal sealed class MachineSubscriptionsSetSharedMemoryEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsSetSharedMemory;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetSharedMemoryAsync(parameters.Get<string>("id"), parameters.Get<bool>("connected"));
    }
}
