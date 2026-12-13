using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Sessions.Endpoints;

/// <summary><c>sessions.stop</c>: <see cref="ISessionsApi" />'s StopAsync.</summary>
internal sealed class SessionsStopEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionStopOutcome>
{
    public override string Method => BackendProtocol.SessionsStop;

    protected override Task<SessionStopOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.StopAsync(parameters.Get<SessionStop>("stop"));
    }
}
