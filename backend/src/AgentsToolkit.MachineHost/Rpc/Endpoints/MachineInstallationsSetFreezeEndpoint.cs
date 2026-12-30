using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.setFreeze</c>: <see cref="IMachineInstallations" />'s SetFreezeAsync.</summary>
internal sealed class MachineInstallationsSetFreezeEndpoint(IMachineInstallations installations)
    : RpcEndpoint<AgentInstalls>
{
    public override string Method => MachineProtocol.InstallationsSetFreeze;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SetFreezeAsync(parameters.Get<AgentKind>("agent"), parameters.Get<bool>("frozen"));
    }
}
