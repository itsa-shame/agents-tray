using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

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
