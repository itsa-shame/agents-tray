using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

/// <summary><c>installations.scan</c>: <see cref="IInstallationsApi" />'s ScanAsync.</summary>
internal sealed class InstallationsScanEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => BackendProtocol.InstallationsScan;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.ScanAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"), cancel);
    }
}
