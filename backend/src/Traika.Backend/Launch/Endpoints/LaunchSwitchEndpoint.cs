using Traika.Domain.Installations;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.switch</c>: <see cref="ILaunchApi" />'s SwitchAsync.</summary>
internal sealed class LaunchSwitchEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchSwitch;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.SwitchAsync(parameters.Get<AgentInstall>("install"), parameters.Get<string>("version"));
    }
}
