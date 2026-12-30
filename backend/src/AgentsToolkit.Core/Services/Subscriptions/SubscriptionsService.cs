using System.Globalization;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Browsers;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Subscriptions;

/// <summary>
///     The subscriptions over the app's state: the slow parts (filling a folder, a sync) run on the thread pool, the save
///     and its <see cref="AppState.Changed" /> on the calling thread, which the app's UI listens on.
/// </summary>
/// <param name="cli">The CLI a new folder's status line runs.</param>
/// <param name="afterCopy">
///     Called with the agent and the folder after items were copied into it: puts the agents' update freeze back
///     (null: nothing to do).
/// </param>
public sealed class SubscriptionsService(
    IAgentsService agents,
    AppState state,
    TrayCli cli,
    ILogger<SubscriptionsService> logger,
    Action<AgentKind, string>? afterCopy = null) : ISubscriptionsService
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

    public AccountsChange SetMaster(string id)
    {
        return Save(state.Accounts.SetMaster(id), "changed a master subscription");
    }

    public AccountsChange SetSharedMemory(string id, bool connected)
    {
        return Save(state.Accounts.SetSharedMemory(id, connected),
            connected ? "connected a subscription to the shared memory" : "took a subscription off the shared memory");
    }

    public AccountsChange SetSharedToolkit(string id, bool connected)
    {
        return Save(state.Accounts.SetSharedToolkit(id, connected),
            connected ? "connected a subscription to the shared toolkit" : "took a subscription off the shared toolkit");
    }

    public AccountsChange Remove(string id)
    {
        var result = state.Accounts.Remove(id);
        if (result.IsOk) TakeTokens(result.Value!);
        return Save(result, "removed a subscription");
    }

    /// <summary>
    ///     A removed subscription leaves its token first: its id may go to a new one, which must not find a token nobody
    ///     gave it.
    /// </summary>
    private void TakeTokens(AccountsState left)
    {
        state.ChangeConfig(config => config with { AgentTokens = config.AgentTokens.KeepingTo(left.LocalIds) }, true);
    }

    public async Task DeleteFolderAsync(AgentKind agent, string id)
    {
        await Task.Run(() => FolderSeed.DeleteFolderOf(state.Paths, agent, id));
        logger.LogInformation("accounts: deleted the {Agent} folder of a removed subscription",
            AgentKinds.Code(agent));
        if (agent == AgentKind.Claude) await Task.Run(() => RepointBrowserHost(state.Paths.FolderFor(agent, id)));
    }

    /// <summary>Claude in Chrome's host no longer runs the deleted folder's wrapper (<see cref="ClaudeBrowserHost" />).</summary>
    private void RepointBrowserHost(string folder)
    {
        var machine = Machine.Current;
        var changed = ClaudeBrowserHost.RepointFrom(
            ClaudeBrowserHost.Manifests(cli.Os, machine, Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")),
            folder,
            ClaudeBrowserHost.Wrapper(cli.Os, ClaudePaths.Resolve(null, machine.Home).ConfigDir));
        if (changed.Count > 0)
            logger.LogInformation("accounts: pointed Claude in Chrome's host back at the main folder ({Count})",
                changed.Count);
    }

    public IReadOnlyList<SeedItem> SeedChoices(AgentKind agent, bool sharedToolkit = true)
    {
        return Copies(agent, sharedToolkit).SeedChoices(FolderOf(state.Accounts.MasterOf(agent)));
    }

    public async Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true)
    {
        var result = state.Accounts.AddWithFolder(agent, name, DateTimeOffset.UtcNow);
        if (!result.IsOk) return result;

        var added = result.Value!.Accounts[^1];
        if (!sharedMemory) result = result.Value.SetSharedMemory(added.Id, false);
        if (!sharedToolkit) result = result.Value!.SetSharedToolkit(added.Id, false);
        var folder = state.Paths.FolderFor(agent, added.Id);
        var source = FolderOf(state.Accounts.MasterOf(agent));
        await Task.Run(() => Fill(Copies(agent, sharedToolkit), source, items, folder));
        afterCopy?.Invoke(agent, folder);
        return Save(result, $"added a subscription ({AgentKinds.Code(agent)}, {items.Count} items to copy)");
    }

    public void PrepareMissingFolders()
    {
        foreach (var account in state.Accounts.Accounts.Where(account => account is { IsLocal: true, HasFolder: true }))
        {
            var folder = state.Paths.FolderFor(account.Agent, account.Id);
            if (Directory.Exists(folder)) continue;

            try
            {
                Directory.CreateDirectory(folder);
                var subscriptions = agents.Find(account.Agent).Subscriptions;
                subscriptions.Seed(subscriptions.MainFolder, folder, [], cli);
                afterCopy?.Invoke(account.Agent, folder);
                logger.LogInformation("accounts: made the missing {Agent} folder of a subscription, to sign in there",
                    AgentKinds.Code(account.Agent));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                logger.LogError(error, "accounts: could not make the {Agent} folder {Folder}",
                    AgentKinds.Code(account.Agent), folder);
            }
        }
    }

    public Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        var (subscriptions, source, target, _) = SyncPair(id, direction);
        var chosen = items ?? subscriptions.SeedItems;
        return Task.Run(() =>
            new SyncReport(subscriptions.Compare(source, target, chosen), null) { Items = subscriptions.SeedItems });
    }

    public async Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        var (subscriptions, source, target, targetAccount) = SyncPair(id, direction);
        var chosen = items ?? subscriptions.SeedItems;
        var backup = BackupFolderFor(targetAccount);
        var report = await Task.Run(() => subscriptions.Mirror(source, target, chosen, backup, cli));
        afterCopy?.Invoke(targetAccount.Agent, target);
        logger.LogInformation("accounts: synced a {Agent} subscription {Direction} its master: {Count} changes",
            AgentKinds.Code(targetAccount.Agent), direction == SyncDirection.FromMaster ? "from" : "to",
            report.Changes.Count);
        return report with { Items = subscriptions.SeedItems };
    }

    public IReadOnlyList<SubscriptionFolder> FoldersOf(AgentKind agent)
    {
        return SubscriptionFolders.For(state.Accounts, agent, agents.Find(agent).Subscriptions.MainFolder,
            state.Paths);
    }

    /// <summary>The folder a subscription runs on: the agent's own for the main one, else its own in the data folder.</summary>
    private string FolderOf(Account account)
    {
        return account.IsMain
            ? agents.Find(account.Agent).Subscriptions.MainFolder
            : state.Paths.FolderFor(account.Agent, account.Id);
    }

    /// <summary>Where a sync or a transfer into the subscription keeps what it replaces or removes.</summary>
    private string BackupFolderFor(Account target)
    {
        return Path.Combine(state.Paths.SyncBackupsDir,
            string.Create(CultureInfo.InvariantCulture,
                $"{DateTime.Now:yyyyMMdd-HHmmss}-{AgentKinds.Code(target.Agent)}-{target.Id}"));
    }

    /// <exception cref="ArgumentException">No such subscription on this machine.</exception>
    private Account Local(string id)
    {
        return state.Accounts.Find(id)
               ?? throw new ArgumentException($"There is no subscription '{id}' on this machine.");
    }

    /// <summary>The agent's copies and the two folders: from the master into the subscription, or the other way.</summary>
    /// <exception cref="ArgumentException">No such subscription, or the master itself.</exception>
    private (IAgentSubscriptions Subscriptions, string Source, string Target, Account TargetAccount) SyncPair(
        string id, SyncDirection direction)
    {
        var account = state.Accounts.Find(id)
                      ?? throw new ArgumentException($"There is no subscription '{id}' on this machine.");
        var master = state.Accounts.MasterOf(account.Agent);
        if (master.Id == account.Id)
            throw new ArgumentException($"'{account.Name}' is the master: there is nothing to sync it with.");

        var folder = FolderOf(account);
        var masterFolder = FolderOf(master);
        var copies = Copies(account.Agent, account.SharedToolkit || master.SharedToolkit);
        return direction == SyncDirection.FromMaster
            ? (copies, masterFolder, folder, account)
            : (copies, folder, masterFolder, master);
    }

    /// <summary>
    ///     The agent's copies between folders; beside the shared toolkit when it is enabled and a side of the copy is
    ///     connected to it (docs/shared-toolkit/PLAN.md, K11), so a copy never carries what the toolkit keeps in step.
    /// </summary>
    private IAgentSubscriptions Copies(AgentKind agent, bool connected)
    {
        var subscriptions = agents.Find(agent).Subscriptions;
        return state.Config.SharedToolkit && connected ? subscriptions.BesideToolkit : subscriptions;
    }

    private AccountsChange Save(AccountsChange result, string done)
    {
        if (!result.IsOk) return result;

        state.UpdateAccounts(result.Value!);
        logger.LogInformation("accounts: {Done}", done);
        return result;
    }

    /// <summary>
    ///     The master's items. A folder left from a removed subscription keeps what it has; a new one that fails to fill
    ///     is removed again.
    /// </summary>
    private void Fill(IAgentSubscriptions subscriptions, string source, IReadOnlyCollection<SeedItem> items, string folder)
    {
        var existed = Directory.Exists(folder);
        try
        {
            subscriptions.Seed(source, folder, items, cli);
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
