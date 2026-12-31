using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
