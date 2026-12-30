using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.focus</c>: <see cref="ISessionsApi" />'s FocusAsync.</summary>
internal sealed class SessionsFocusEndpoint(ISessionsApi sessions) : RpcEndpoint<SessionFocusOutcome>
{
    public override string Method => BackendProtocol.SessionsFocus;

    protected override Task<SessionFocusOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.FocusAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"), cancel);
    }
}
