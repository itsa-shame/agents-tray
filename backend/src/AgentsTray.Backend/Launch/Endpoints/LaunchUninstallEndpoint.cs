using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.uninstall</c>: <see cref="ILaunchApi" />'s UninstallAsync.</summary>
internal sealed class LaunchUninstallEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchUninstall;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.UninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
