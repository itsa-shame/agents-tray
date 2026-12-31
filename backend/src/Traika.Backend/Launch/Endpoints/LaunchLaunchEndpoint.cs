using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.launch</c>: <see cref="ILaunchApi" />'s LaunchAsync.</summary>
internal sealed class LaunchLaunchEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchLaunch;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.LaunchAsync(parameters.Get<LaunchRequest>("request"));
    }
}
