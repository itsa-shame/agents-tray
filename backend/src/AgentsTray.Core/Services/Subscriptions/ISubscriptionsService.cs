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

    /// <summary>Removes the subscription; its folder (Codex, Antigravity) stays until <see cref="DeleteFolderAsync" />.</summary>
    AccountsChange Remove(string id);

    /// <summary>Deletes the folder of a removed Codex or Antigravity subscription (off the calling thread).</summary>
    Task DeleteFolderAsync(AgentKind agent, string id);

    /// <summary>What the agent's own folder has to copy into a new subscription's folder; none for Claude.</summary>
    IReadOnlyList<SeedItem> SeedChoices(AgentKind agent);

    /// <summary>
    ///     Adds a Codex or Antigravity subscription, its folder filled with the chosen items first (off the calling
    ///     thread; a new folder that fails to fill is removed again). The new subscription is the last one.
    /// </summary>
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items);

    /// <summary>
    ///     Adds a Claude subscription on a setup token, protected off the calling thread (the key store may ask to be
    ///     unlocked).
    /// </summary>
    Task<AccountsChange> AddWithTokenAsync(string name, string token);

    /// <summary>
    ///     Every folder the agent's subscriptions run on, the main one (the agent's own) first; none for an agent whose
    ///     subscriptions are tokens (Claude).
    /// </summary>
    IReadOnlyList<SubscriptionFolder> FoldersOf(AgentKind agent);
}