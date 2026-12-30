using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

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
