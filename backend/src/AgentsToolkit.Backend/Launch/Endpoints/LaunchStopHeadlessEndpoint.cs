using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary>The endpoint of <see cref="BackendProtocol.LaunchStopHeadless" />: <see cref="ILaunchApi" />'s StopHeadlessAsync.</summary>
internal sealed class LaunchStopHeadlessEndpoint(ILaunchApi launch) : RpcEndpoint<HeadlessRun>
{
    public override string Method => BackendProtocol.LaunchStopHeadless;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.StopHeadlessAsync(parameters.Get<string>("id"));
    }
}
