using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.stop</c>: <see cref="ISessionsApi" />'s StopAsync.</summary>
internal sealed class SessionsStopEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionStopOutcome>
{
    public override string Method => BackendProtocol.SessionsStop;

    protected override Task<SessionStopOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.StopAsync(parameters.Get<SessionStop>("stop"));
    }
}
