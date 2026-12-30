using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.scan</c>: <see cref="IMachineInstallations" />'s ScanAsync.</summary>
internal sealed class MachineInstallationsScanEndpoint(IMachineInstallations installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => MachineProtocol.InstallationsScan;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.ScanAsync(parameters.Get<AgentKind>("agent"), cancel);
    }
}
