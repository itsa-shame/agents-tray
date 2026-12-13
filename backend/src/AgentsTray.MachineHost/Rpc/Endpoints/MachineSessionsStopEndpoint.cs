using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.sessions.stop</c>: <see cref="IMachineSessions" />'s StopAsync.</summary>
internal sealed class MachineSessionsStopEndpoint(IMachineSessions sessions) : RpcEndpoint<SessionStopOutcome>
{
    public override string Method => MachineProtocol.SessionsStop;

    protected override Task<SessionStopOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.StopAsync(parameters.Get<SessionStop>("stop"));
    }
}
