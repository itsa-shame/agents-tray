using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineMemory(RpcConnection machine) : IMachineMemory
{
    public Task<MachineMemory> StateAsync(CancellationToken cancel)
    {
        return machine.CallAsync<MachineMemory>(MachineProtocol.MemoryState, RpcArgs.Empty, cancel);
    }

    public Task<MachineMemory> InstallAsync(string stagedFolder, CancellationToken cancel)
    {
        return machine.CallAsync<MachineMemory>(MachineProtocol.MemoryInstall, RpcArgs.Of("stagedFolder", stagedFolder),
            cancel);
    }

    public Task<MachineMemory> ConnectAsync(int port, string? key, IReadOnlyList<MemoryRoute> routes,
        CancellationToken cancel)
    {
        return machine.CallAsync<MachineMemory>(MachineProtocol.MemoryConnect,
            RpcArgs.Of("port", port, "key", key, "routes", routes), cancel);
    }

    public Task SetRoutesAsync(IReadOnlyList<MemoryRoute> routes, CancellationToken cancel)
    {
        return machine.CallAsync(MachineProtocol.MemorySetRoutes, RpcArgs.Of("routes", routes), cancel);
    }

    public Task<MachineMemory> DisconnectAsync(CancellationToken cancel)
    {
        return machine.CallAsync<MachineMemory>(MachineProtocol.MemoryDisconnect, RpcArgs.Empty, cancel);
    }
}
