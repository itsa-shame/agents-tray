using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Sessions.Endpoints;

/// <summary><c>sessions.focus</c>: <see cref="ISessionsApi" />'s FocusAsync.</summary>
internal sealed class SessionsFocusEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionFocusOutcome>
{
    public override string Method => BackendProtocol.SessionsFocus;

    protected override Task<SessionFocusOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.FocusAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"), cancel);
    }
}
