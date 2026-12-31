using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.connect</c>: <see cref="IMachineMemory" />'s ConnectAsync.</summary>
internal sealed class MachineMemoryConnectEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryConnect;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.ConnectAsync(parameters.Get<int>("port"), parameters.Optional<string>("key"),
            parameters.Get<List<MemoryRoute>>("routes"), cancel);
    }
}
