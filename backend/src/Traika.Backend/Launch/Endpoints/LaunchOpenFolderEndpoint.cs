using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.openFolder</c>: <see cref="ILaunchApi" />'s OpenFolderAsync.</summary>
internal sealed class LaunchOpenFolderEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchOpenFolder;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.OpenFolderAsync(parameters.Get<string>("folder"));
    }
}
