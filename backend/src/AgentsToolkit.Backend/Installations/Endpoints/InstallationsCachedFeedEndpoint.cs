using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.cachedFeed</c>: <see cref="IInstallationsApi" />'s CachedFeedAsync.</summary>
internal sealed class InstallationsCachedFeedEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentFeed?>
{
    public override string Method => BackendProtocol.InstallationsCachedFeed;

    protected override Task<AgentFeed?> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.CachedFeedAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"));
    }
}
