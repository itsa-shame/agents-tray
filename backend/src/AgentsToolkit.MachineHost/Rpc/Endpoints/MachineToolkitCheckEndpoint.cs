using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.check</c>: <see cref="IMachineToolkit" />'s CheckAsync.</summary>
internal sealed class MachineToolkitCheckEndpoint(IMachineToolkit toolkit) : RpcEndpoint<IReadOnlyList<ToolkitNotesData>>
{
    public override string Method => MachineProtocol.ToolkitCheck;

    protected override Task<IReadOnlyList<ToolkitNotesData>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.CheckAsync(parameters.Get<string>("accountId"), parameters.Get<List<ToolkitWriteData>>("items"),
            cancel);
    }
}
