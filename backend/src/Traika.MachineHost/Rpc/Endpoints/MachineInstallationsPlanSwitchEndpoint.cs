using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
