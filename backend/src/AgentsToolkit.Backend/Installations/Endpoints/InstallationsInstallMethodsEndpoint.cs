using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Installations.Endpoints;

/// <summary><c>installations.installMethods</c>: <see cref="IInstallationsApi" />'s InstallMethodsAsync.</summary>
internal sealed class InstallationsInstallMethodsEndpoint(IInstallationsApi installations)
    : RpcEndpoint<IReadOnlyList<InstallMethod>>
{
    public override string Method => BackendProtocol.InstallationsInstallMethods;

    protected override Task<IReadOnlyList<InstallMethod>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.InstallMethodsAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"));
    }
}
