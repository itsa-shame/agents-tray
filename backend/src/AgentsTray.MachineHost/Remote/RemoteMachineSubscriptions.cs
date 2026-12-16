using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Remote;

internal sealed class RemoteMachineSubscriptions(RpcConnection machine) : IMachineSubscriptions
{
    public Task<AccountsChange> RenameAsync(string id, string name)
    {
        return machine.CallAsync<AccountsChange>(MachineProtocol.SubscriptionsRename, RpcArgs.Of("id", id, "name", name));
    }

    public Task<AccountsChange> RemoveAsync(string id)
    {
        return machine.CallAsync<AccountsChange>(MachineProtocol.SubscriptionsRemove, RpcArgs.Of("id", id));
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return machine.CallAsync(MachineProtocol.SubscriptionsDeleteFolder, RpcArgs.Of("agent", agent, "id", id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return machine.CallAsync<IReadOnlyList<SeedItem>>(MachineProtocol.SubscriptionsSeedChoices,
            RpcArgs.Of("agent", agent));
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        IReadOnlyList<string>? sources = null, bool sharedMemory = true)
    {
        return machine.CallAsync<AccountsChange>(MachineProtocol.SubscriptionsAddWithFolder,
            RpcArgs.Of("agent", agent, "name", name, "items", items, "sources", sources, "sharedMemory",
                sharedMemory));
    }

    public Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return machine.CallAsync<TransferReport>(MachineProtocol.SubscriptionsTransferPreview,
            RpcArgs.Of("id", id, "agent", agent, "sources", sources, "kinds", kinds));
    }

    public Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return machine.CallAsync<TransferReport>(MachineProtocol.SubscriptionsTransfer,
            RpcArgs.Of("id", id, "sources", sources, "kinds", kinds));
    }

    public Task<AccountsChange> SetMasterAsync(string id)
    {
        return machine.CallAsync<AccountsChange>(MachineProtocol.SubscriptionsSetMaster, RpcArgs.Of("id", id));
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected)
    {
        return machine.CallAsync<AccountsChange>(MachineProtocol.SubscriptionsSetSharedMemory,
            RpcArgs.Of("id", id, "connected", connected));
    }

    public Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return machine.CallAsync<SyncReport>(MachineProtocol.SubscriptionsSyncPreview,
            RpcArgs.Of("id", id, "direction", direction, "items", items));
    }

    public Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return machine.CallAsync<SyncReport>(MachineProtocol.SubscriptionsSync,
            RpcArgs.Of("id", id, "direction", direction, "items", items));
    }
}
