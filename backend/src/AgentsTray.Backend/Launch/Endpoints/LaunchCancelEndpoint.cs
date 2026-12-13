using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.cancel</c>: <see cref="ILaunchApi" />'s CancelAsync.</summary>
internal sealed class LaunchCancelEndpoint(ILaunchApi launch) : RpcEndpoint<bool>
{
    public override string Method => BackendProtocol.LaunchCancel;

    protected override Task<bool> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.CancelAsync(parameters.Get<string>("id"));
    }
}
