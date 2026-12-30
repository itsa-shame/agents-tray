using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.feed</c>: <see cref="IInstallationsApi" />'s FeedAsync.</summary>
internal sealed class InstallationsFeedEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentFeed>
{
    public override string Method => BackendProtocol.InstallationsFeed;

    protected override Task<AgentFeed> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.FeedAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<bool>("refresh"), cancel);
    }
}
