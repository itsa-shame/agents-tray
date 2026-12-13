using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.openFolder</c>: <see cref="ILaunchApi" />'s OpenFolderAsync.</summary>
internal sealed class LaunchOpenFolderEndpoint(ILaunchApi launch) : RpcEndpoint<LaunchOutcome>
{
    public override string Method => BackendProtocol.LaunchOpenFolder;

    protected override Task<LaunchOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.OpenFolderAsync(parameters.Get<string>("folder"));
    }
}
