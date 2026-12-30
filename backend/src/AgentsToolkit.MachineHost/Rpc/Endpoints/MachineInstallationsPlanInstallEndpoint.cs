using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.installations.planInstall</c>: <see cref="IMachineInstallations" />'s PlanInstallAsync.
/// </summary>
internal sealed class MachineInstallationsPlanInstallEndpoint(IMachineInstallations installations)
    : RpcEndpoint<SwitchPlan>
{
    public override string Method => MachineProtocol.InstallationsPlanInstall;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanInstallAsync(parameters.Get<AgentKind>("agent"),
            parameters.Get<InstallMethod>("method"));
    }
}
