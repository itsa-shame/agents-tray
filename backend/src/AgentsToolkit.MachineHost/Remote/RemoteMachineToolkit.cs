using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineToolkit(RpcConnection machine) : IMachineToolkit
{
    public Task<IReadOnlyList<string>> FoldersAsync(CancellationToken cancel)
    {
        return machine.CallAsync<IReadOnlyList<string>>(MachineProtocol.ToolkitFolders, RpcArgs.Empty, cancel);
    }

    public Task<ToolkitSnapshotData> ReadAsync(string accountId, CancellationToken cancel)
    {
        return machine.CallAsync<ToolkitSnapshotData>(MachineProtocol.ToolkitRead, RpcArgs.Of("accountId", accountId), cancel);
    }

    public Task<IReadOnlyList<ToolkitOutcomeData>> ApplyAsync(string accountId, IReadOnlyList<ToolkitWriteData> writes,
        IReadOnlyList<string> removes, IReadOnlyList<string> own, string label, CancellationToken cancel)
    {
        return machine.CallAsync<IReadOnlyList<ToolkitOutcomeData>>(MachineProtocol.ToolkitApply,
            RpcArgs.Of("accountId", accountId, "writes", writes, "removes", removes, "own", own, "label", label), cancel);
    }

    public Task<IReadOnlyList<ToolkitNotesData>> CheckAsync(string accountId, IReadOnlyList<ToolkitWriteData> items,
        CancellationToken cancel)
    {
        return machine.CallAsync<IReadOnlyList<ToolkitNotesData>>(MachineProtocol.ToolkitCheck,
            RpcArgs.Of("accountId", accountId, "items", items), cancel);
    }

    public Task<string> ClaimAsync(string installId, CancellationToken cancel)
    {
        return machine.CallAsync<string>(MachineProtocol.ToolkitClaim, RpcArgs.Of("installId", installId), cancel);
    }

    public Task<string?> OwnerAsync(CancellationToken cancel)
    {
        return machine.CallOptionalAsync<string>(MachineProtocol.ToolkitOwner, RpcArgs.Empty, cancel);
    }

    public Task SetEnabledAsync(bool enabled, CancellationToken cancel)
    {
        return machine.CallAsync(MachineProtocol.ToolkitSetEnabled, RpcArgs.Of("enabled", enabled), cancel);
    }
}
