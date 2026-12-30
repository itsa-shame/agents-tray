using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.state</c>: <see cref="IMachineMemory" />'s StateAsync.</summary>
internal sealed class MachineMemoryStateEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryState;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.StateAsync(cancel);
    }
}
