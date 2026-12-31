using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

/// <summary><c>installations.planSwitch</c>: <see cref="IInstallationsApi" />'s PlanSwitchAsync.</summary>
internal sealed class InstallationsPlanSwitchEndpoint(IInstallationsApi installations) : RpcEndpoint<SwitchPlan>
{
    public override string Method => BackendProtocol.InstallationsPlanSwitch;

    protected override Task<SwitchPlan> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.PlanSwitchAsync(parameters.Get<AgentInstall>("install"),
            parameters.Get<string>("version"));
    }
}
