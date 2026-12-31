using Traika.Backend.Rpc;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Sessions.Endpoints;

/// <summary><c>sessions.attach</c>: <see cref="ISessionsApi" />'s AttachAsync.</summary>
internal sealed class SessionsAttachEndpoint(ISessionsApi sessions) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.SessionsAttach;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.AttachAsync(MachineParameter.Of(parameters), parameters.Get<int>("pid"));
    }
}
