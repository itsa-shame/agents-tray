using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.deleteFolder</c>: <see cref="ISubscriptionsApi" />'s DeleteFolderAsync.</summary>
internal sealed class SubscriptionsDeleteFolderEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint
{
    public override string Method => BackendProtocol.SubscriptionsDeleteFolder;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.DeleteFolderAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("id"));
    }
}
