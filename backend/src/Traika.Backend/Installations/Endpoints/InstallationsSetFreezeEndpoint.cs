using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Installations.Endpoints;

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
