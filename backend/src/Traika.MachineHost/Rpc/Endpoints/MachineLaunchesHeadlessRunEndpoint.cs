using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.headlessRun</c>: <see cref="IMachineLaunches" />'s HeadlessRunAsync.</summary>
internal sealed class MachineLaunchesHeadlessRunEndpoint(IMachineLaunches launches) : RpcEndpoint<HeadlessRun>
{
    public override string Method => MachineProtocol.LaunchesHeadlessRun;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.HeadlessRunAsync(parameters.Get<string>("id"), parameters.Optional<int>("waitSeconds"));
    }
}
