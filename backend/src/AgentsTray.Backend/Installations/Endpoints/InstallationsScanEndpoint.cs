using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Installations.Endpoints;

/// <summary><c>installations.scan</c>: <see cref="IInstallationsApi" />'s ScanAsync.</summary>
internal sealed class InstallationsScanEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => BackendProtocol.InstallationsScan;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.ScanAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"), cancel);
    }
}
