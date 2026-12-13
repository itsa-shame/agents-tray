using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Installations.Endpoints;

/// <summary><c>installations.snapshot</c>: <see cref="IInstallationsApi" />'s SnapshotAsync.</summary>
internal sealed class InstallationsSnapshotEndpoint(IInstallationsApi installations) : RpcEndpoint<VersionsSnapshot>
{
    public override string Method => BackendProtocol.InstallationsSnapshot;

    protected override Task<VersionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SnapshotAsync(MachineParameter.Of(parameters), cancel);
    }
}
