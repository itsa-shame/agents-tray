using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.planUninstall</c>: <see cref="IInstallationsApi" />'s PlanUninstallAsync.</summary>
internal sealed class InstallationsPlanUninstallEndpoint(IInstallationsApi installations) : RpcEndpoint<SwitchPlan>
{
    public override string Method => BackendProtocol.InstallationsPlanUninstall;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanUninstallAsync(parameters.Get<AgentInstall>("install"));
    }
}
