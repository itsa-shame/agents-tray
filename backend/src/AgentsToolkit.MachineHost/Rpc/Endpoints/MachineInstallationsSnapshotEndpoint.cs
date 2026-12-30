using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.snapshot</c>: <see cref="IMachineInstallations" />'s SnapshotAsync.</summary>
internal sealed class MachineInstallationsSnapshotEndpoint(IMachineInstallations installations)
    : RpcEndpoint<VersionsSnapshot>
{
    public override string Method => MachineProtocol.InstallationsSnapshot;

    protected override Task<VersionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SnapshotAsync(cancel);
    }
}
