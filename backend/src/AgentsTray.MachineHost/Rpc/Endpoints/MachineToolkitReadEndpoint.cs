using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.read</c>: <see cref="IMachineToolkit" />'s ReadAsync.</summary>
internal sealed class MachineToolkitReadEndpoint(IMachineToolkit toolkit) : RpcEndpoint<ToolkitSnapshotData>
{
    public override string Method => MachineProtocol.ToolkitRead;

    protected override Task<ToolkitSnapshotData> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ReadAsync(parameters.Get<string>("accountId"), cancel);
    }
}
