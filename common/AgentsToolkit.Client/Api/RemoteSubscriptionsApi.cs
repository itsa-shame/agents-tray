using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

using AgentsToolkit.Protocol.Rpc;
namespace AgentsToolkit.Client.Api;

internal sealed class RemoteSubscriptionsApi(RemoteBackend backend) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string? machineId, string id, string name)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRename,
            RpcArgs.Of("machineId", machineId, "id", id, "name", name));
    }

    public Task<AccountsChange> SetDefaultAsync(string? machineId, string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetDefault,
            RpcArgs.Of("machineId", machineId, "id", id));
    }

    public Task<AccountsChange> RemoveAsync(string? machineId, string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRemove,
            RpcArgs.Of("machineId", machineId, "id", id));
    }

    public Task DeleteFolderAsync(string? machineId, AgentKind agent, string id)
    {
        return backend.CallAsync(BackendProtocol.SubscriptionsDeleteFolder,
            RpcArgs.Of("machineId", machineId, "agent", agent, "id", id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent, bool sharedToolkit = true)
    {
        return backend.CallAsync<IReadOnlyList<SeedItem>>(BackendProtocol.SubscriptionsSeedChoices,
            RpcArgs.Of("machineId", machineId, "agent", agent, "sharedToolkit", sharedToolkit));
    }

    public Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsAddWithFolder,
            RpcArgs.Of("machineId", machineId, "agent", agent, "name", name, "items", items, "sharedMemory",
                sharedMemory, "sharedToolkit", sharedToolkit));
    }

    public Task<AccountsChange> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetSharedToolkit,
            RpcArgs.Of("machineId", machineId, "id", id, "connected", connected, "choices", choices));
    }

    public Task<AccountsChange> SetMasterAsync(string? machineId, string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetMaster,
            RpcArgs.Of("machineId", machineId, "id", id));
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string? machineId, string id, bool connected)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetSharedMemory,
            RpcArgs.Of("machineId", machineId, "id", id, "connected", connected));
    }

    public Task<SyncReport> SyncPreviewAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items)
    {
        return backend.CallAsync<SyncReport>(BackendProtocol.SubscriptionsSyncPreview,
            RpcArgs.Of("machineId", machineId, "id", id, "direction", direction, "items", items));
    }

    public Task<SyncReport> SyncAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items)
    {
        return backend.CallAsync<SyncReport>(BackendProtocol.SubscriptionsSync,
            RpcArgs.Of("machineId", machineId, "id", id, "direction", direction, "items", items));
    }
}
