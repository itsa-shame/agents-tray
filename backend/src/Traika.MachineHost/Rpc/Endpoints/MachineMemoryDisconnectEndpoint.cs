using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.disconnect</c>: <see cref="IMachineMemory" />'s DisconnectAsync.</summary>
internal sealed class MachineMemoryDisconnectEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryDisconnect;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.DisconnectAsync(cancel);
    }
}
