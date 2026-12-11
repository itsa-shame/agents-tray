using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Subscriptions;

/// <summary>
///     The subscriptions over the app's state: the slow parts (filling a folder, protecting a token) run on the thread
///     pool, the save and its <see cref="AppState.Changed" /> on the calling thread, which the app's UI listens on.
/// </summary>
/// <param name="protector">Made when first needed: on macOS and Linux it opens the key store.</param>
/// <param name="cli">The CLI a new Antigravity folder's status line runs.</param>
public sealed class SubscriptionsService(
    IAgentsService agents,
    AppState state,
    Func<ITokenProtector> protector,
    TrayCli cli,
    ILogger<SubscriptionsService> logger) : ISubscriptionsService
{
    public AccountsState Accounts => state.Accounts;

    public AccountsChange Rename(string id, string name)
    {
        return Save(state.Accounts.Rename(id, name), "renamed a subscription");
    }

    public AccountsChange SetDefault(string id)
    {
        return Save(state.Accounts.SetDefault(id), "changed a default subscription");
    }

    public AccountsChange SetDefaultTo(Account account)
    {
        return Save(state.Accounts.SetDefaultTo(account), "changed a default subscription to a server's");
    }

    public AccountsChange Remove(string id)
    {
        return Save(state.Accounts.Remove(id), "removed a subscription");
    }

    public async Task DeleteFolderAsync(AgentKind agent, string id)
    {
        await Task.Run(() => FolderSeed.DeleteFolderOf(state.Paths, agent, id));
        logger.LogInformation("accounts: deleted the {Agent} folder of a removed subscription",
            AgentKinds.Code(agent));
    }

    public IReadOnlyList<SeedItem> SeedChoices(AgentKind agent)
    {
        return agents.Find(agent).Subscriptions.SeedChoices();
    }

    public async Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items)
    {
        var result = state.Accounts.AddWithFolder(agent, name, DateTimeOffset.UtcNow);
        if (!result.IsOk) return result;

        var folder = state.Paths.FolderFor(agent, result.Value!.Accounts[^1].Id);
        await Task.Run(() => Seed(agents.Find(agent).Subscriptions, folder, items));
        return Save(result,
            $"added a subscription ({AgentKinds.Code(agent)}, {items.Count} items to copy)");
    }

    public async Task<AccountsChange> AddWithTokenAsync(string name, string token)
    {
        var accounts = state.Accounts;
        var result = await Task.Run(() =>
            accounts.AddWithToken(name, token, protector(), DateTimeOffset.UtcNow));
        return Save(result, "added a subscription");
    }

    public IReadOnlyList<SubscriptionFolder> FoldersOf(AgentKind agent)
    {
        return agents.Find(agent).Subscriptions.MainFolder is { } main
            ? SubscriptionFolders.For(state.Accounts, agent, main, state.Paths)
            : [];
    }

    private AccountsChange Save(AccountsChange result, string done)
    {
        if (!result.IsOk) return result;

        state.UpdateAccounts(result.Value!);
        logger.LogInformation("accounts: {Done}", done);
        return result;
    }

    /// <summary>A folder left from a removed subscription keeps its own items; a new one that fails to fill is removed again.</summary>
    private void Seed(IAgentSubscriptions subscriptions, string folder, IReadOnlyCollection<SeedItem> items)
    {
        var existed = Directory.Exists(folder);
        try
        {
            subscriptions.Seed(folder, items, cli);
        }
        catch (Exception error) when (!existed && error is IOException or UnauthorizedAccessException)
        {
            try
            {
                Directory.Delete(folder, true);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // The half-filled folder stays; adding the same name again keeps what it has.
                logger.LogWarning(cleanup, "accounts: could not remove the half-filled folder {Folder}", folder);
            }

            throw;
        }
    }
}