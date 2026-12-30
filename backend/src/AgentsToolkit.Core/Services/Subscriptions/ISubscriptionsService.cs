using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Subscriptions;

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

    /// <summary>Connects the subscription to the shared toolkit or takes it off (<see cref="AccountsState.SetSharedToolkit" />).</summary>
    AccountsChange SetSharedToolkit(string id, bool connected);

    /// <summary>Removes the subscription; its folder stays until <see cref="DeleteFolderAsync" />.</summary>
    AccountsChange Remove(string id);

    /// <summary>Deletes the folder of a removed subscription (off the calling thread).</summary>
    Task DeleteFolderAsync(AgentKind agent, string id);

    /// <summary>
    ///     What the agent's master has to copy into a new subscription's folder; without the shared toolkit's kinds when
    ///     the toolkit is enabled and the new subscription is to be connected (<paramref name="sharedToolkit" />).
    /// </summary>
    IReadOnlyList<SeedItem> SeedChoices(AgentKind agent, bool sharedToolkit = true);

    /// <summary>
    ///     Adds a subscription in a folder of its own, the folder filled with the chosen items of the agent's master first
    ///     (off the calling thread; a new folder that fails to fill is removed again). The new subscription is the last one.
    /// </summary>
    /// <param name="sharedMemory">Whether the new subscription is connected to the shared memory.</param>
    /// <param name="sharedToolkit">
    ///     Whether it is connected to the shared toolkit: while the toolkit is enabled its kinds are then left out of the
    ///     copy from the master, and the toolkit's next pass fills them.
    /// </param>
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items,
        bool sharedMemory = true, bool sharedToolkit = true);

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