using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.openDataFolder</c>: <see cref="ILaunchApi" />'s OpenDataFolderAsync.</summary>
internal sealed class LaunchOpenDataFolderEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchOpenDataFolder;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.OpenDataFolderAsync();
    }
}
