using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.setSharedToolkit</c>: <see cref="ISubscriptionsApi" />'s SetSharedToolkitAsync.</summary>
internal sealed class SubscriptionsSetSharedToolkitEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsSetSharedToolkit;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SetSharedToolkitAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<bool>("connected"), parameters.Optional<Dictionary<string, string>>("choices"));
    }
}
