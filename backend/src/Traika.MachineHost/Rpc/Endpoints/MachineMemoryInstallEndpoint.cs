using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.memory.install</c>: <see cref="IMachineMemory" />'s InstallAsync.</summary>
internal sealed class MachineMemoryInstallEndpoint(IMachineMemory memory) : RpcEndpoint<MachineMemory>
{
    public override string Method => MachineProtocol.MemoryInstall;

    protected override Task<MachineMemory> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.InstallAsync(parameters.Get<string>("stagedFolder"), cancel);
    }
}
