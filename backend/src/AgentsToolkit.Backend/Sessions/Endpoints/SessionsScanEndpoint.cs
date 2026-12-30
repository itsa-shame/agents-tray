using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.scan</c>: <see cref="ISessionsApi" />'s ScanAsync.</summary>
internal sealed class SessionsScanEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionsSnapshot>
{
    public override string Method => BackendProtocol.SessionsScan;

    protected override Task<SessionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.ScanAsync(parameters.Get<SessionsQuery>("query"), cancel);
    }
}
