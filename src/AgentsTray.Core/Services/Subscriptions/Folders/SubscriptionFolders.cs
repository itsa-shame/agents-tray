using AgentsTray.Core.Paths;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Subscriptions.Folders;

public static class SubscriptionFolders
{
    /// <summary>
    ///     The main subscription's folder (<paramref name="mainFolder" />, the agent's own) first, then one per other
    ///     subscription of the agent, in the app's data folder.
    /// </summary>
    public static IReadOnlyList<SubscriptionFolder> For(AccountsState accounts, AgentKind agent, string mainFolder,
        AppPaths app)
    {
        return accounts.Of(agent)
            .OrderByDescending(account => account.IsMain)
            .Select(account => new SubscriptionFolder(account.Id,
                account.IsMain ? mainFolder : app.FolderFor(agent, account.Id)))
            .ToList();
    }
}