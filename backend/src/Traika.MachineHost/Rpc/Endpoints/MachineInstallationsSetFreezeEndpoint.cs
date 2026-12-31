using Traika.Domain.Agents;
using Traika.Domain.Installations;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.installations.setFreeze</c>: <see cref="IMachineInstallations" />'s SetFreezeAsync.</summary>
internal sealed class MachineInstallationsSetFreezeEndpoint(IMachineInstallations installations)
    : RpcEndpoint<AgentInstalls>
{
    public override string Method => MachineProtocol.InstallationsSetFreeze;

    protected override Task<AgentInstalls> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return installations.SetFreezeAsync(parameters.Get<AgentKind>("agent"), parameters.Get<bool>("frozen"));
    }
}
