using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Protocol.Api;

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

    /// <summary>
    ///     What the agent's master can copy into a new subscription's folder; without the shared toolkit's kinds when
    ///     the toolkit is enabled there and the new subscription is to be connected (<paramref name="sharedToolkit" />).
    /// </summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent, bool sharedToolkit = true);

    /// <summary>A subscription in a folder of its own (any agent), with the chosen items of the master copied in.</summary>
    /// <param name="sharedMemory">Whether the new subscription is connected to the shared memory.</param>
    /// <param name="sharedToolkit">Whether it is connected to the shared toolkit, whose next pass fills it.</param>
    Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true);

    /// <summary>
    ///     Connects the subscription to the shared toolkit or takes it off (docs/shared-toolkit/PLAN.md, U4, U7, K9).
    ///     Taken off, its folder keeps what it holds. Connected while the toolkit is enabled, its folder joins it as a
    ///     merge (<c>toolkit.mergePreview</c> with it as the joining one): every conflict needs a choice, or nothing
    ///     changes and the call is refused.
    /// </summary>
    Task<AccountsChange> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null);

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
