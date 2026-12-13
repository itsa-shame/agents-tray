using AgentsTray.Backend.Rpc;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Installations.Endpoints;

/// <summary><c>installations.setFreeze</c>: <see cref="IInstallationsApi" />'s SetFreezeAsync.</summary>
internal sealed class InstallationsSetFreezeEndpoint(IInstallationsApi installations) : RpcEndpoint<AgentInstalls>
{
    public override string Method => BackendProtocol.InstallationsSetFreeze;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SetFreezeAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<bool>("frozen"));
    }
}
