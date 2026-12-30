using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary>
///     <c>machine.installations.installMethods</c>: <see cref="IMachineInstallations" />'s InstallMethodsAsync.
/// </summary>
internal sealed class MachineInstallationsInstallMethodsEndpoint(IMachineInstallations installations)
    : RpcEndpoint<IReadOnlyList<InstallMethod>>
{
    public override string Method => MachineProtocol.InstallationsInstallMethods;

    protected override Task<IReadOnlyList<InstallMethod>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.InstallMethodsAsync(parameters.Get<AgentKind>("agent"));
    }
}
