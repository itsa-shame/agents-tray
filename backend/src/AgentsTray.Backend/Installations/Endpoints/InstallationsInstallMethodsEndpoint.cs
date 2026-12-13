using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Installations.Endpoints;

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
