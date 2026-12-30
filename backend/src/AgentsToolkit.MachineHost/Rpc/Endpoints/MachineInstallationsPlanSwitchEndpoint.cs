using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.planSwitch</c>: <see cref="IMachineInstallations" />'s PlanSwitchAsync.</summary>
internal sealed class MachineInstallationsPlanSwitchEndpoint(IMachineInstallations installations)
    : RpcEndpoint<SwitchPlan>
{
    public override string Method => MachineProtocol.InstallationsPlanSwitch;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanSwitchAsync(parameters.Get<AgentInstall>("install"),
            parameters.Get<string>("version"));
    }
}
