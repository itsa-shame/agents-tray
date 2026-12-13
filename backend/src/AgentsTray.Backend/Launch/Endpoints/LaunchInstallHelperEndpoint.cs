using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.installHelper</c>: <see cref="ILaunchApi" />'s InstallHelperAsync.</summary>
internal sealed class LaunchInstallHelperEndpoint(ILaunchApi launch) : RpcEndpoint<HelperInstallOutcome>
{
    public override string Method => BackendProtocol.LaunchInstallHelper;

    protected override Task<HelperInstallOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.InstallHelperAsync(parameters.Get<string>("appId"));
    }
}
