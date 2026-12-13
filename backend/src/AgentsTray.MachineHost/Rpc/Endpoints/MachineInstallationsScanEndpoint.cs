using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.scan</c>: <see cref="IMachineInstallations" />'s ScanAsync.</summary>
internal sealed class MachineInstallationsScanEndpoint(IMachineInstallations installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => MachineProtocol.InstallationsScan;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.ScanAsync(parameters.Get<AgentKind>("agent"), cancel);
    }
}
