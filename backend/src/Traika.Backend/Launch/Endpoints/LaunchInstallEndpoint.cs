using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.install</c>: <see cref="ILaunchApi" />'s InstallAsync.</summary>
internal sealed class LaunchInstallEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchInstall;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.InstallAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<InstallMethod>("method"));
    }
}
