using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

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

    /// <summary>Deletes a removed Codex or Antigravity subscription's folder.</summary>
    Task DeleteFolderAsync(string? machineId, AgentKind agent, string id);

    /// <summary>What the agent's main folder can copy into a new subscription's folder.</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent);

    /// <summary>A Codex or Antigravity subscription in a folder of its own, with the chosen items copied in.</summary>
    Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items);

    /// <summary>A Claude subscription with its setup token (kept protected).</summary>
    Task<AccountsChange> AddWithTokenAsync(string? machineId, string name, string token);
}
