using Traika.Backend.Rpc;
using Traika.Domain.Accounts;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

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
