using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.planInstall</c>: <see cref="IInstallationsApi" />'s PlanInstallAsync.</summary>
internal sealed class InstallationsPlanInstallEndpoint(IInstallationsApi installations) : RpcEndpoint<SwitchPlan>
{
    public override string Method => BackendProtocol.InstallationsPlanInstall;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanInstallAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<InstallMethod>("method"));
    }
}
