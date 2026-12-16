using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.MachineHost;

/// <summary>A machine's own subscriptions: they live in its database, their tokens under its key.</summary>
public interface IMachineSubscriptions
{
    Task<AccountsChange> RenameAsync(string id, string name);

    Task<AccountsChange> RemoveAsync(string id);

    Task DeleteFolderAsync(AgentKind agent, string id);

    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent);

    /// <param name="sources">Subscriptions of the machine whose skills, rules and MCP servers the new folder takes too.</param>
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        IReadOnlyList<string>? sources = null, bool sharedMemory = true);

    /// <summary>
    ///     What copying the kinds from the machine's subscriptions <paramref name="sources" /> would change in the
    ///     subscription (null: one of <paramref name="agent" /> that is not added yet).
    /// </summary>
    Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    /// <summary>Copies the kinds from the machine's subscriptions <paramref name="sources" /> into the subscription.</summary>
    Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    Task<AccountsChange> SetMasterAsync(string id);

    /// <summary>Connects the subscription to the shared memory, or takes it off (its own switch on its machine).</summary>
    Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected);

    Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);
}
