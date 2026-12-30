using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.installations.planUninstall</c>: <see cref="IMachineInstallations" />'s PlanUninstallAsync.
/// </summary>
internal sealed class MachineInstallationsPlanUninstallEndpoint(IMachineInstallations installations)
    : RpcEndpoint<SwitchPlan>
{
    public override string Method => MachineProtocol.InstallationsPlanUninstall;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanUninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
