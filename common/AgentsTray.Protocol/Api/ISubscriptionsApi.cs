using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The subscriptions of a machine (<c>machineId</c>, null = this computer): each change is checked by the domain's
///     rules (a refusal is the change's error), saved, then published through <see cref="IBackendState" />.
/// </summary>
public interface ISubscriptionsApi
{
    Task<AccountsChange> RenameAsync(string? machineId, string id, string name);

    Task<AccountsChange> SetDefaultAsync(string? machineId, string id);

    Task<AccountsChange> RemoveAsync(string? machineId, string id);

    /// <summary>Deletes a removed subscription's folder.</summary>
    Task DeleteFolderAsync(string? machineId, AgentKind agent, string id);

    /// <summary>What the agent's master can copy into a new subscription's folder.</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent);

    /// <summary>A subscription in a folder of its own (any agent), with the chosen items of the master copied in.</summary>
    /// <param name="sources">
    ///     Subscriptions of that machine, of any agent, whose skills, rules and MCP servers the folder takes after the
    ///     master's items, in this order: what the folder has by then stays (docs/shared-memory/PLAN.md, T7).
    /// </param>
    /// <param name="sharedMemory">Whether the new subscription is connected to the shared memory.</param>
    Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, IReadOnlyList<string>? sources = null, bool sharedMemory = true);

    /// <summary>
    ///     What copying skills, rules, MCP servers or the instructions (<paramref name="kinds" />) from other
    ///     subscriptions of the machine, of any agent, would change in the subscription: entries added, entries of the
    ///     same name replaced, nothing removed; with what the target agent will not honour of each
    ///     (<c>TransferChange.Notes</c>). Nothing is written.
    /// </summary>
    /// <param name="id">The subscription written to; null for one not added yet, of <paramref name="agent" />.</param>
    /// <param name="agent">Read only without an <paramref name="id" />.</param>
    /// <param name="sources">In this order: of two entries of one name, the first source's is taken.</param>
    Task<TransferReport> TransferPreviewAsync(string? machineId, string? id, AgentKind agent,
        IReadOnlyList<string> sources, IReadOnlyCollection<TransferKind> kinds);

    /// <summary>
    ///     Copies what <see cref="TransferPreviewAsync" /> lists, every replaced entry backed up first
    ///     (<c>TransferReport.BackupFolder</c>).
    /// </summary>
    Task<TransferReport> TransferAsync(string? machineId, string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    /// <summary>Makes the subscription its agent's master on its machine (a Claude token cannot be).</summary>
    Task<AccountsChange> SetMasterAsync(string? machineId, string id);

    /// <summary>
    ///     Connects the subscription to the shared memory or takes it off (<c>Account.SharedMemory</c>;
    ///     docs/shared-memory/PLAN.md, decision 4). While shared memory is enabled on its machine, the tray writes or
    ///     removes the store's entries in the subscription's folder.
    /// </summary>
    Task<AccountsChange> SetSharedMemoryAsync(string? machineId, string id, bool connected);

    /// <summary>What a sync of the subscription with its agent's master would change; nothing is written.</summary>
    Task<SyncReport> SyncPreviewAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items);

    /// <summary>
    ///     Mirrors the chosen items between the subscription and its agent's master, what is replaced or removed backed
    ///     up first.
    /// </summary>
    Task<SyncReport> SyncAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items);
}
