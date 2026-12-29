using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary>The endpoint of <see cref="BackendProtocol.LaunchHeadlessRun" />: <see cref="ILaunchApi" />'s HeadlessRunAsync.</summary>
internal sealed class LaunchHeadlessRunEndpoint(ILaunchApi launch) : RpcEndpoint<HeadlessRun>
{
    public override string Method => BackendProtocol.LaunchHeadlessRun;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.HeadlessRunAsync(parameters.Get<string>("id"), parameters.Optional<int>("waitSeconds"));
    }
}
