using Traika.Backend.Rpc;
using Traika.Domain.Sessions;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Sessions.Endpoints;

/// <summary><c>sessions.focus</c>: <see cref="ISessionsApi" />'s FocusAsync.</summary>
internal sealed class SessionsFocusEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionFocusOutcome>
{
    public override string Method => BackendProtocol.SessionsFocus;

    protected override Task<SessionFocusOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.FocusAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"), cancel);
    }
}
