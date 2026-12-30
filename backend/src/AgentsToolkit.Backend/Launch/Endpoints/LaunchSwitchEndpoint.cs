using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary><c>launch.switch</c>: <see cref="ILaunchApi" />'s SwitchAsync.</summary>
internal sealed class LaunchSwitchEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchSwitch;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.SwitchAsync(parameters.Get<AgentInstall>("install"), parameters.Get<string>("version"));
    }
}
