using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.seedChoices</c>: <see cref="ISubscriptionsApi" />'s SeedChoicesAsync.</summary>
internal sealed class SubscriptionsSeedChoicesEndpoint(ISubscriptionsApi subscriptions)
    : RpcEndpoint<IReadOnlyList<SeedItem>>
{
    public override string Method => BackendProtocol.SubscriptionsSeedChoices;

    protected override Task<IReadOnlyList<SeedItem>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SeedChoicesAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Optional<bool?>("sharedToolkit") ?? true);
    }
}
