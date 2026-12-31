using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
