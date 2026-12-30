using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.subscriptions.deleteFolder</c>: <see cref="IMachineSubscriptions" />'s DeleteFolderAsync.
/// </summary>
internal sealed class MachineSubscriptionsDeleteFolderEndpoint(IMachineSubscriptions subscriptions) : RpcEndpoint
{
    public override string Method => MachineProtocol.SubscriptionsDeleteFolder;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.DeleteFolderAsync(parameters.Get<AgentKind>("agent"), parameters.Get<string>("id"));
    }
}
