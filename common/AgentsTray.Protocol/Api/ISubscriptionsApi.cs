using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The subscriptions: each change is checked by the domain's rules (a refusal is the change's error), saved, then
///     published through <see cref="IBackendState" />.
/// </summary>
public interface ISubscriptionsApi
{
    Task<AccountsChange> RenameAsync(string id, string name);

    Task<AccountsChange> SetDefaultAsync(string id);

    Task<AccountsChange> RemoveAsync(string id);

    /// <summary>Deletes a removed Codex or Antigravity subscription's folder.</summary>
    Task DeleteFolderAsync(AgentKind agent, string id);

    /// <summary>What the agent's main folder can copy into a new subscription's folder.</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent);

    /// <summary>A Codex or Antigravity subscription in a folder of its own, with the chosen items copied in.</summary>
    Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items);

    /// <summary>A Claude subscription with its setup token (kept protected).</summary>
    Task<AccountsChange> AddWithTokenAsync(string name, string token);
}
