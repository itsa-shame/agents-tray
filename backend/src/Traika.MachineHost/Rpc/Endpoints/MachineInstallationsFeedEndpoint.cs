using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.feed</c>: <see cref="IMachineInstallations" />'s FeedAsync.</summary>
internal sealed class MachineInstallationsFeedEndpoint(IMachineInstallations installations) : RpcEndpoint<AgentFeed>
{
    public override string Method => MachineProtocol.InstallationsFeed;

    protected override Task<AgentFeed> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.FeedAsync(parameters.Get<AgentKind>("agent"), parameters.Get<bool>("refresh"), cancel);
    }
}
