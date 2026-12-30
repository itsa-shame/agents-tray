using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.feed</c>: <see cref="IMachineInstallations" />'s FeedAsync.</summary>
internal sealed class MachineInstallationsFeedEndpoint(IMachineInstallations installations) : RpcEndpoint<AgentFeed>
{
    public override string Method => MachineProtocol.InstallationsFeed;

    protected override Task<AgentFeed> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.FeedAsync(parameters.Get<AgentKind>("agent"), parameters.Get<bool>("refresh"), cancel);
    }
}
