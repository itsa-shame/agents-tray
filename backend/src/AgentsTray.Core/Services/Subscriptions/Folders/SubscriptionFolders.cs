using AgentsTray.Core.Paths;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Subscriptions.Folders;

public static class SubscriptionFolders
{
    /// <summary>
    ///     The main subscription's folder (<paramref name="mainFolder" />, the agent's own) first, then one per other
    ///     subscription of the agent with a folder of its own, in the app's data folder (a Claude token has none). This
    ///     computer's subscriptions only.
    /// </summary>
    public static IReadOnlyList<SubscriptionFolder> For(AccountsState accounts, AgentKind agent, string mainFolder,
        AppPaths app)
    {
        return accounts.Of(agent)
            .Where(account => account.IsLocal && (account.IsMain || account.HasFolder))
            .OrderByDescending(account => account.IsMain)
            .Select(account => new SubscriptionFolder(account.Id,
                account.IsMain ? mainFolder : app.FolderFor(agent, account.Id)))
            .ToList();
    }
}