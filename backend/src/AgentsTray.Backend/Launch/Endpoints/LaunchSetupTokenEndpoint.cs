using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.setupToken</c>: <see cref="ILaunchApi" />'s SetupTokenAsync.</summary>
internal sealed class LaunchSetupTokenEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchSetupToken;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.SetupTokenAsync(MachineParameter.Of(parameters));
    }
}
