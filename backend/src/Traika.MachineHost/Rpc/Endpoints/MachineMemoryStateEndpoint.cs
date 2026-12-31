using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.state</c>: <see cref="IMachineMemory" />'s StateAsync.</summary>
internal sealed class MachineMemoryStateEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryState;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.StateAsync(cancel);
    }
}
