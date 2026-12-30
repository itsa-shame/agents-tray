using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.attach</c>: <see cref="ISessionsApi" />'s AttachAsync.</summary>
internal sealed class SessionsAttachEndpoint(ISessionsApi sessions) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.SessionsAttach;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.AttachAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"));
    }
}
