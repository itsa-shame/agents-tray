using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.snapshot</c>: <see cref="IInstallationsApi" />'s SnapshotAsync.</summary>
internal sealed class InstallationsSnapshotEndpoint(IInstallationsApi installations) : RpcEndpoint<VersionsSnapshot>
{
    public override string Method => BackendProtocol.InstallationsSnapshot;

    protected override Task<VersionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SnapshotAsync(MachineParameter.Of(parameters), cancel);
    }
}
