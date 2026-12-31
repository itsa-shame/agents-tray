using Traika.Core.Paths;
using Traika.Domain.Accounts;
using Traika.Domain.Agents;

namespace Traika.Core.Services.Subscriptions.Folders;

public static class SubscriptionFolders
{
    /// <summary>
    ///     The main subscription's folder (<paramref name="mainFolder" />, the agent's own) first, then one per other
    ///     subscription of the agent, each in a folder of its own in the app's data folder. This computer's
    ///     subscriptions only.
    /// </summary>
    public static IReadOnlyList<SubscriptionFolder> For(AccountsState accounts, AgentKind agent, string mainFolder,
        AppPaths app)
    {
        return accounts.Of(agent)
            .Where(account => account.IsLocal)
            .OrderByDescending(account => account.IsMain)
            .Select(account => new SubscriptionFolder(account.Id,
                account.IsMain ? mainFolder : app.FolderFor(agent, account.Id)))
            .ToList();
    }
}