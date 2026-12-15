using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Subscriptions;

/// <summary>
///     The subscriptions of every agent: adding (a Claude setup token, a Codex or Antigravity folder), renaming,
///     removing, the default per agent, and where each runs. Every change is checked by the domain's rules
///     (<see cref="AccountsState" />'s changes) and saved before it is published; a rule's refusal comes back in the result, a disk
///     or key store failure is thrown (<see cref="IOException" />, <see cref="UnauthorizedAccessException" />,
///     <see cref="TokenProtectionException" />).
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
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items);

    /// <summary>
    ///     What a sync of the subscription with its agent's master would change (<see cref="SyncDirection" />): the chosen
    ///     items mirrored, off the calling thread.
    /// </summary>
    /// <exception cref="ArgumentException">No such subscription, a Claude token, or the master itself.</exception>
    Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    /// <summary>
    ///     Mirrors the chosen items between the subscription and its agent's master, what is replaced or removed backed
    ///     up first (<see cref="SyncReport.BackupFolder" />); the app's status line and the update freeze are put back.
    /// </summary>
    /// <exception cref="ArgumentException">No such subscription, a Claude token, or the master itself.</exception>
    Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items);

    /// <summary>
    ///     Adds a Claude subscription on a setup token, protected off the calling thread (the key store may ask to be
    ///     unlocked).
    /// </summary>
    Task<AccountsChange> AddWithTokenAsync(string name, string token);

    /// <summary>
    ///     Every folder the agent's subscriptions run on, the main one (the agent's own) first; a Claude token runs on the
    ///     main one and adds none.
    /// </summary>
    IReadOnlyList<SubscriptionFolder> FoldersOf(AgentKind agent);
}