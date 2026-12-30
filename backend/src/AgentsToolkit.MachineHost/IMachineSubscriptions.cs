using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.MachineHost;

/// <summary>A machine's own subscriptions: they live in its database, their tokens under its key.</summary>
public interface IMachineSubscriptions
{
    Task<AccountsChange> RenameAsync(string id, string name);

    Task<AccountsChange> RemoveAsync(string id);

    Task DeleteFolderAsync(AgentKind agent, string id);

    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent, bool sharedToolkit = true);

    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        bool sharedMemory = true, bool sharedToolkit = true);

    Task<AccountsChange> SetMasterAsync(string id);

    /// <summary>Connects the subscription to the shared memory, or takes it off (its own switch on its machine).</summary>
    Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected);

    /// <summary>Connects the subscription to the shared toolkit, or takes it off (its own switch on its machine).</summary>
    Task<AccountsChange> SetSharedToolkitAsync(string id, bool connected);

    Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);
}
