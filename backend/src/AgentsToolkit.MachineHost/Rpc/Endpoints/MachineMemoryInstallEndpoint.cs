using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.install</c>: <see cref="IMachineMemory" />'s InstallAsync.</summary>
internal sealed class MachineMemoryInstallEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryInstall;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.InstallAsync(parameters.Get<string>("stagedFolder"), cancel);
    }
}
