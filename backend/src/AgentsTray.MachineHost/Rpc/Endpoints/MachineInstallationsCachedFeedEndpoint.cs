using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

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
