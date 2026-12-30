using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary><c>launch.cancel</c>: <see cref="ILaunchApi" />'s CancelAsync.</summary>
internal sealed class LaunchCancelEndpoint(ILaunchApi launch) : RpcEndpoint<bool>
{
    public override string Method => BackendProtocol.LaunchCancel;

    protected override Task<bool> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.CancelAsync(parameters.Get<string>("id"));
    }
}
