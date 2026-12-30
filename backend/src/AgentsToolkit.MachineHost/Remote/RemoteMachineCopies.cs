using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineCopies(RpcConnection machine) : IMachineCopies
{
    public Task<string> PrepareAsync(string name, CopySetup setup, CancellationToken cancel)
    {
        return machine.CallAsync<string>(MachineProtocol.CopiesPrepare, RpcArgs.Of("name", name, "setup", setup), cancel);
    }

    public Task<CopyRefs> RefsAsync(string name, CancellationToken cancel)
    {
        return machine.CallAsync<CopyRefs>(MachineProtocol.CopiesRefs, RpcArgs.Of("name", name), cancel);
    }

    public Task<RefMovesOutcome> MoveRefsAsync(string name, IReadOnlyList<RefMove> moves, CancellationToken cancel)
    {
        return machine.CallAsync<RefMovesOutcome>(MachineProtocol.CopiesMoveRefs, RpcArgs.Of("name", name, "moves", moves),
            cancel);
    }

    public Task<string> SetAsideAsync(string name, string path, CancellationToken cancel)
    {
        return machine.CallAsync<string>(MachineProtocol.CopiesSetAside, RpcArgs.Of("name", name, "path", path), cancel);
    }

    public Task RemoveAsync(string name, CancellationToken cancel)
    {
        return machine.CallAsync(MachineProtocol.CopiesRemove, RpcArgs.Of("name", name), cancel);
    }
}
