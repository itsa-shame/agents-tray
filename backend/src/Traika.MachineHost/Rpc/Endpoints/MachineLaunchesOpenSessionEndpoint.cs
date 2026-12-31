using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.openSession</c>: <see cref="IMachineLaunches" />'s OpenSessionAsync.</summary>
internal sealed class MachineLaunchesOpenSessionEndpoint(IMachineLaunches launches) : RpcEndpoint<OpenedSession>
{
    public override string Method => MachineProtocol.LaunchesOpenSession;

    protected override Task<OpenedSession> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.OpenSessionAsync(parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt"),
            parameters.Optional<bool>("send"));
    }
}
