using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.MachineHost;

/// <summary>A machine's own subscriptions: they live in its database, their tokens under its key.</summary>
public interface IMachineSubscriptions
{
    Task<AccountsChange> RenameAsync(string id, string name);

    Task<AccountsChange> RemoveAsync(string id);

    Task DeleteFolderAsync(AgentKind agent, string id);

    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent);

    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items);

    Task<AccountsChange> AddWithTokenAsync(string name, string token);

    Task<AccountsChange> SetMasterAsync(string id);

    Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);
}
