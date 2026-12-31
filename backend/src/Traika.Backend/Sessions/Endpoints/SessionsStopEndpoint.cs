using Traika.Domain.Sessions;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Sessions.Endpoints;

/// <summary><c>sessions.stop</c>: <see cref="ISessionsApi" />'s StopAsync.</summary>
internal sealed class SessionsStopEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionStopOutcome>
{
    public override string Method => BackendProtocol.SessionsStop;

    protected override Task<SessionStopOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.StopAsync(parameters.Get<SessionStop>("stop"));
    }
}
