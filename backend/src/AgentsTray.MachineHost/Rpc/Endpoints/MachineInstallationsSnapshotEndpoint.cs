using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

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
