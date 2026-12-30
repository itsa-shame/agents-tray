using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.cachedFeed</c>: <see cref="IMachineInstallations" />'s CachedFeedAsync.</summary>
internal sealed class MachineInstallationsCachedFeedEndpoint(IMachineInstallations installations)
    : RpcEndpoint<AgentFeed?>
{
    public override string Method => MachineProtocol.InstallationsCachedFeed;

    protected override Task<AgentFeed?> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.CachedFeedAsync(parameters.Get<AgentKind>("agent"));
    }
}
