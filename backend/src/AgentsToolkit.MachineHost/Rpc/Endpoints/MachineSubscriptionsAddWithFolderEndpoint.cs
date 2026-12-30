using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.subscriptions.addWithFolder</c>: <see cref="IMachineSubscriptions" />'s AddWithFolderAsync.
/// </summary>
internal sealed class MachineSubscriptionsAddWithFolderEndpoint(IMachineSubscriptions subscriptions)
    : RpcEndpoint<AccountsChange>
{
    public override string Method => MachineProtocol.SubscriptionsAddWithFolder;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.AddWithFolderAsync(parameters.Get<AgentKind>("agent"), parameters.Get<string>("name"),
            parameters.Get<List<SeedItem>>("items"), parameters.Optional<bool?>("sharedMemory") ?? true,
            parameters.Optional<bool?>("sharedToolkit") ?? true);
    }
}
