using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.addWithFolder</c>: <see cref="ISubscriptionsApi" />'s AddWithFolderAsync.</summary>
internal sealed class SubscriptionsAddWithFolderEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsAddWithFolder;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.AddWithFolderAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("name"), parameters.Get<List<SeedItem>>("items"),
            parameters.Optional<bool?>("sharedMemory") ?? true, parameters.Optional<bool?>("sharedToolkit") ?? true);
    }
}
