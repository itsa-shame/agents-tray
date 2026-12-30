using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.subscriptions.seedChoices</c>: <see cref="IMachineSubscriptions" />'s SeedChoicesAsync.
/// </summary>
internal sealed class MachineSubscriptionsSeedChoicesEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<IReadOnlyList<SeedItem>>
{
    public override string Method => MachineProtocol.SubscriptionsSeedChoices;

    protected override Task<IReadOnlyList<SeedItem>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.SeedChoicesAsync(parameters.Get<AgentKind>("agent"),
            parameters.Optional<bool?>("sharedToolkit") ?? true);
    }
}
