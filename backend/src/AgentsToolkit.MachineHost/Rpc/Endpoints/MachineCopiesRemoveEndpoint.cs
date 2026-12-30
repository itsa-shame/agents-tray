using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.remove</c>: <see cref="IMachineCopies" />'s RemoveAsync.</summary>
internal sealed class MachineCopiesRemoveEndpoint(IMachineCopies copies) : RpcEndpoint
{
    public override string Method => MachineProtocol.CopiesRemove;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.RemoveAsync(parameters.Get<string>("name"), cancel);
    }
}
