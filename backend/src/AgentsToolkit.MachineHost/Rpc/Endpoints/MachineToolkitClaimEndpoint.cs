using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.claim</c>: <see cref="IMachineToolkit" />'s ClaimAsync.</summary>
internal sealed class MachineToolkitClaimEndpoint(IMachineToolkit toolkit) : RpcEndpoint<string>
{
    public override string Method => MachineProtocol.ToolkitClaim;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ClaimAsync(parameters.Get<string>("installId"), cancel);
    }
}
