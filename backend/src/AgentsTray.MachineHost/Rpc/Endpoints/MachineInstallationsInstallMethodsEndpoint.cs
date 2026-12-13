using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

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
