using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions;

/// <summary>
///     The subscriptions of every agent: adding one in a folder of its own, renaming, removing, the default and the master
///     per agent, the sync with the master, and where each runs. Every change is checked by the domain's rules
///     (<see cref="AccountsState" />'s changes) and saved before it is published; a rule's refusal comes back in the result, a disk
///     failure is thrown (<see cref="IOException" />, <see cref="UnauthorizedAccessException" />).
/// </summary>
public interface ISubscriptionsService
{
    AccountsState Accounts { get; }

    AccountsChange Rename(string id, string name);

    AccountsChange SetDefault(string id);

    /// <summary>
    ///     A server's subscription made the default of its agent (the local user's choice, saved here by its key); the
    ///     caller found it among the server's.
    /// </summary>
    AccountsChange SetDefaultTo(Account account);

    /// <summary>Makes the subscription its agent's master (<see cref="AccountsState.SetMaster" />).</summary>
    AccountsChange SetMaster(string id);

    /// <summary>
    ///     Connects the subscription to the shared memory or takes it off (<see cref="AccountsState.SetSharedMemory" />);
    ///     its folder follows where the machine keeps the shared memory's entries.
    /// </summary>
    AccountsChange SetSharedMemory(string id, bool connected);

    /// <summary>Removes the subscription; its folder stays until <see cref="DeleteFolderAsync" />.</summary>
    AccountsChange Remove(string id);

    /// <summary>Deletes the folder of a removed subscription (off the calling thread).</summary>
    Task DeleteFolderAsync(AgentKind agent, string id);

    /// <summary>What the agent's master has to copy into a new subscription's folder.</summary>
    IReadOnlyList<SeedItem> SeedChoices(AgentKind agent);

    /// <summary>
    ///     Adds a subscription in a folder of its own, the folder filled with the chosen items of the agent's master first
    ///     (off the calling thread; a new folder that fails to fill is removed again). The new subscription is the last one.
    /// </summary>
    /// <param name="sources">
    ///     Subscriptions of this machine, of any agent, whose skills, rules and MCP servers the folder takes after the
    ///     master's items, in this order: what it has by then stays (docs/shared-memory/PLAN.md, T7).
    /// </param>
    /// <param name="sharedMemory">Whether the new subscription is connected to the shared memory.</param>
    /// <exception cref="ArgumentException">A source is no subscription of this machine.</exception>
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        IReadOnlyList<string>? sources = null, bool sharedMemory = true);

    /// <summary>
    ///     What copying the kinds from the sources (subscriptions of this machine, of any agent, in this order) would
    ///     change in the subscription: entries added, entries of the same name replaced, nothing removed
    ///     (docs/shared-memory/PLAN.md, T2). Nothing is written.
    /// </summary>
    /// <param name="id">The subscription written to; null for one that is not added yet, of <paramref name="agent" />.</param>
    /// <param name="agent">Read only without an <paramref name="id" />.</param>
    /// <exception cref="ArgumentException">No such subscription, or a source that is the target.</exception>
    Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    /// <summary>
    ///     Copies the kinds from the sources into the subscription, what is replaced backed up first
    ///     (<see cref="TransferReport.BackupFolder" />).
    /// </summary>
    /// <exception cref="ArgumentException">No such subscription, or a source that is the target.</exception>
    Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    /// <summary>
    ///     What a sync of the subscription with its agent's master would change (<see cref="SyncDirection" />): the chosen
    ///     items mirrored, off the calling thread.
    /// </summary>
    /// <exception cref="ArgumentException">No such subscription, or the master itself.</exception>
    Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    /// <summary>
    ///     Mirrors the chosen items between the subscription and its agent's master, what is replaced or removed backed
    ///     up first (<see cref="SyncReport.BackupFolder" />); the app's status line and the update freeze are put back.
    /// </summary>
    /// <exception cref="ArgumentException">No such subscription, or the master itself.</exception>
    Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    /// <summary>
    ///     Makes the folder of every subscription of this machine that has none (a Claude subscription that was a setup
    ///     token before schema 8, or a folder deleted by hand): empty but for the status line, with the update freeze, so
    ///     the agent asks for its sign-in there. A folder that cannot be made is logged and left for the next start.
    /// </summary>
    void PrepareMissingFolders();

    /// <summary>Every folder the agent's subscriptions run on, the main one (the agent's own) first.</summary>
    IReadOnlyList<SubscriptionFolder> FoldersOf(AgentKind agent);
}