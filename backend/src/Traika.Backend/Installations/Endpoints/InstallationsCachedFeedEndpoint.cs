using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

/// <summary><c>installations.cachedFeed</c>: <see cref="IInstallationsApi" />'s CachedFeedAsync.</summary>
internal sealed class InstallationsCachedFeedEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentFeed?>
{
    public override string Method => BackendProtocol.InstallationsCachedFeed;

    protected override Task<AgentFeed?> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.CachedFeedAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"));
    }
}
