using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.openSession</c>: <see cref="IMachineLaunches" />'s OpenSessionAsync.</summary>
internal sealed class MachineLaunchesOpenSessionEndpoint(IMachineLaunches launches) : RpcEndpoint<OpenedSession>
{
    public override string Method => MachineProtocol.LaunchesOpenSession;

    protected override Task<OpenedSession> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.OpenSessionAsync(parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt"));
    }
}
