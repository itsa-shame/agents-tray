using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.runHeadless</c>: <see cref="IMachineLaunches" />'s RunHeadlessAsync.</summary>
internal sealed class MachineLaunchesRunHeadlessEndpoint(IMachineLaunches launches) : RpcEndpoint<HeadlessRun>
{
    public override string Method => MachineProtocol.LaunchesRunHeadless;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.RunHeadlessAsync(parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt"),
            parameters.Optional<int>("caller"));
    }
}
