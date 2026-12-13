using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Sessions.Endpoints;

/// <summary><c>sessions.attach</c>: <see cref="ISessionsApi" />'s AttachAsync.</summary>
internal sealed class SessionsAttachEndpoint(ISessionsApi sessions) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.SessionsAttach;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.AttachAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"));
    }
}
