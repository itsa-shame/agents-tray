using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.apps</c>: <see cref="ILaunchApi" />'s AppsAsync.</summary>
internal sealed class LaunchAppsEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchAppsSnapshot>
{
    public override string Method => BackendProtocol.LaunchApps;

    protected override Task<LaunchAppsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.AppsAsync(parameters.Optional<bool>("fresh"));
    }
}
