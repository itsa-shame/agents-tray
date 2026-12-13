using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Sessions.Endpoints;

/// <summary><c>sessions.scan</c>: <see cref="ISessionsApi" />'s ScanAsync.</summary>
internal sealed class SessionsScanEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionsSnapshot>
{
    public override string Method => BackendProtocol.SessionsScan;

    protected override Task<SessionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.ScanAsync(parameters.Get<SessionsQuery>("query"), cancel);
    }
}
