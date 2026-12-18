using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.owner</c>: <see cref="IMachineToolkit" />'s OwnerAsync.</summary>
internal sealed class MachineToolkitOwnerEndpoint(IMachineToolkit toolkit) : RpcEndpoint<string?>
{
    public override string Method => MachineProtocol.ToolkitOwner;

    protected override Task<string?> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.OwnerAsync(cancel);
    }
}
