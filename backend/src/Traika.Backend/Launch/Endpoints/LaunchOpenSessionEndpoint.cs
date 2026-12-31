using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.openSession</c>: <see cref="ILaunchApi" />'s OpenSessionAsync.</summary>
internal sealed class LaunchOpenSessionEndpoint(ILaunchApi launch) : RpcEndpoint<OpenedSession>
{
    public override string Method => BackendProtocol.LaunchOpenSession;

    protected override Task<OpenedSession> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.OpenSessionAsync(parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt"),
            parameters.Optional<string>("token") ?? "", parameters.Optional<bool>("send"));
    }
}
