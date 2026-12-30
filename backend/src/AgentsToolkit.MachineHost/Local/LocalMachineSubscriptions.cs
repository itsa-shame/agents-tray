using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.MachineHost.Errors;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This computer's subscriptions over the subscriptions service; copying folders runs off the caller's thread.</summary>
public sealed class LocalMachineSubscriptions(ISubscriptionsService subscriptions) : IMachineSubscriptions
{
    public Task<AccountsChange> RenameAsync(string id, string name)
    {
        return BackendErrors.Now(() => subscriptions.Rename(id, name));
    }

    public Task<AccountsChange> RemoveAsync(string id)
    {
        return BackendErrors.Now(() => subscriptions.Remove(id));
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return BackendErrors.RunAsync(() => subscriptions.DeleteFolderAsync(agent, id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent, bool sharedToolkit = true)
    {
        return BackendErrors.OffThread(() => subscriptions.SeedChoices(agent, sharedToolkit));
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        bool sharedMemory = true, bool sharedToolkit = true)
    {
        return BackendErrors.RunAsync(() =>
            subscriptions.AddWithFolderAsync(agent, name, items, sharedMemory, sharedToolkit));
    }

    public Task<AccountsChange> SetMasterAsync(string id)
    {
        return BackendErrors.Now(() => subscriptions.SetMaster(id));
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected)
    {
        return BackendErrors.Now(() => subscriptions.SetSharedMemory(id, connected));
    }

    public Task<AccountsChange> SetSharedToolkitAsync(string id, bool connected)
    {
        return BackendErrors.Now(() => subscriptions.SetSharedToolkit(id, connected));
    }

    public Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return BackendErrors.RunAsync(() => subscriptions.SyncPreviewAsync(id, direction, items));
    }

    public Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return BackendErrors.RunAsync(() => subscriptions.SyncAsync(id, direction, items));
    }
}
