using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.sessions.stop</c>: <see cref="IMachineSessions" />'s StopAsync.</summary>
internal sealed class MachineSessionsStopEndpoint(IMachineSessions sessions) : RpcEndpoint<SessionStopOutcome>
{
    public override string Method => MachineProtocol.SessionsStop;

    protected override Task<SessionStopOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.StopAsync(parameters.Get<SessionStop>("stop"));
    }
}
