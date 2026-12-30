using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary>The endpoint of <see cref="BackendProtocol.LaunchHeadlessRun" />: <see cref="ILaunchApi" />'s HeadlessRunAsync.</summary>
internal sealed class LaunchHeadlessRunEndpoint(ILaunchApi launch) : RpcEndpoint<HeadlessRun>
{
    public override string Method => BackendProtocol.LaunchHeadlessRun;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.HeadlessRunAsync(parameters.Get<string>("id"), parameters.Optional<int>("waitSeconds"));
    }
}
