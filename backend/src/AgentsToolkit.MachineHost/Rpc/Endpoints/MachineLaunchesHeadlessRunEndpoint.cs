using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.headlessRun</c>: <see cref="IMachineLaunches" />'s HeadlessRunAsync.</summary>
internal sealed class MachineLaunchesHeadlessRunEndpoint(IMachineLaunches launches) : RpcEndpoint<HeadlessRun>
{
    public override string Method => MachineProtocol.LaunchesHeadlessRun;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.HeadlessRunAsync(parameters.Get<string>("id"), parameters.Optional<int>("waitSeconds"));
    }
}
