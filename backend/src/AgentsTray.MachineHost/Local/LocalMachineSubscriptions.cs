using AgentsTray.MachineHost.Errors;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.MachineHost.Local;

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

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return BackendErrors.OffThread(() => subscriptions.SeedChoices(agent));
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        IReadOnlyList<string>? sources = null, bool sharedMemory = true)
    {
        return BackendErrors.RunAsync(() => subscriptions.AddWithFolderAsync(agent, name, items, sources, sharedMemory));
    }

    public Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return BackendErrors.RunAsync(() => subscriptions.TransferPreviewAsync(id, agent, sources, kinds));
    }

    public Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return BackendErrors.RunAsync(() => subscriptions.TransferAsync(id, sources, kinds));
    }

    public Task<AccountsChange> SetMasterAsync(string id)
    {
        return BackendErrors.Now(() => subscriptions.SetMaster(id));
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected)
    {
        return BackendErrors.Now(() => subscriptions.SetSharedMemory(id, connected));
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
