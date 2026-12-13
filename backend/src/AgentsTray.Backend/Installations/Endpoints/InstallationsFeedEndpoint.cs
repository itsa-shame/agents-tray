using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Installations.Endpoints;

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
