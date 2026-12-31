using Traika.Backend.Rpc;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

/// <summary><c>installations.snapshot</c>: <see cref="IInstallationsApi" />'s SnapshotAsync.</summary>
internal sealed class InstallationsSnapshotEndpoint(IInstallationsApi installations) : RpcEndpoint<VersionsSnapshot>
{
    public override string Method => BackendProtocol.InstallationsSnapshot;

    protected override Task<VersionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SnapshotAsync(MachineParameter.Of(parameters), cancel);
    }
}
