using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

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
