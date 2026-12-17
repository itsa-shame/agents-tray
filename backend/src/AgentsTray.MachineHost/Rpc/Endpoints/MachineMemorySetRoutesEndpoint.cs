using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.setRoutes</c>: <see cref="IMachineMemory" />'s SetRoutesAsync.</summary>
internal sealed class MachineMemorySetRoutesEndpoint(IMachineMemory memory) : RpcEndpoint
{
    public override string Method => MachineProtocol.MemorySetRoutes;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.SetRoutesAsync(parameters.Get<List<MemoryRoute>>("routes"), cancel);
    }
}
