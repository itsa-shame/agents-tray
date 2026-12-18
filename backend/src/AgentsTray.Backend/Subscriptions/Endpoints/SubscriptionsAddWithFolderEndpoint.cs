using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Subscriptions.Endpoints;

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
