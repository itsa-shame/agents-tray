using Traika.Domain.Sessions;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Sessions.Endpoints;

/// <summary><c>sessions.scan</c>: <see cref="ISessionsApi" />'s ScanAsync.</summary>
internal sealed class SessionsScanEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionsSnapshot>
{
    public override string Method => BackendProtocol.SessionsScan;

    protected override Task<SessionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.ScanAsync(parameters.Get<SessionsQuery>("query"), cancel);
    }
}
