using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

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
