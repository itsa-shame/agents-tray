using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary><c>launch.installHelper</c>: <see cref="ILaunchApi" />'s InstallHelperAsync.</summary>
internal sealed class LaunchInstallHelperEndpoint(ILaunchApi launch) : RpcEndpoint<HelperInstallOutcome>
{
    public override string Method => BackendProtocol.LaunchInstallHelper;

    protected override Task<HelperInstallOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.InstallHelperAsync(parameters.Get<string>("appId"));
    }
}
