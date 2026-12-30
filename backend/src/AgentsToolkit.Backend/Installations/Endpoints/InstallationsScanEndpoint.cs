using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.scan</c>: <see cref="IInstallationsApi" />'s ScanAsync.</summary>
internal sealed class InstallationsScanEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => BackendProtocol.InstallationsScan;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.ScanAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"), cancel);
    }
}
