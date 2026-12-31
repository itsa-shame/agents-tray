using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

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
