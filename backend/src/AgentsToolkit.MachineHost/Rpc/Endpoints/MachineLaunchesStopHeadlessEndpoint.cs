using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.stopHeadless</c>: <see cref="IMachineLaunches" />'s StopHeadlessAsync.</summary>
internal sealed class MachineLaunchesStopHeadlessEndpoint(IMachineLaunches launches) : RpcEndpoint<HeadlessRun>
{
    public override string Method => MachineProtocol.LaunchesStopHeadless;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.StopHeadlessAsync(parameters.Get<string>("id"));
    }
}
