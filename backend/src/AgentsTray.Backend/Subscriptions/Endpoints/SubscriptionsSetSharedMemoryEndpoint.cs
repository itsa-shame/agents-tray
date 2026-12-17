using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.setSharedMemory</c>: <see cref="ISubscriptionsApi" />'s SetSharedMemoryAsync.</summary>
internal sealed class SubscriptionsSetSharedMemoryEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsSetSharedMemory;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetSharedMemoryAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<bool>("connected"));
    }
}
