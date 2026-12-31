using Traika.Domain.Launch.Methods;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.apps</c>: <see cref="ILaunchApi" />'s AppsAsync.</summary>
internal sealed class LaunchAppsEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchAppsSnapshot>
{
    public override string Method => BackendProtocol.LaunchApps;

    protected override Task<LaunchAppsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.AppsAsync(parameters.Optional<bool>("fresh"));
    }
}
