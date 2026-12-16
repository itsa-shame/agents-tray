using System.Globalization;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Browsers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Memory.Connection;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Core.Services.Subscriptions.Transfer;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Subscriptions;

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

    /// <summary>What a new subscription's folder takes from the other subscriptions chosen for it.</summary>
    private static readonly TransferKind[] NewFolderKinds =
        [TransferKind.Skills, TransferKind.Rules, TransferKind.Servers];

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

    public AccountsChange Remove(string id)
    {
        return Save(state.Accounts.Remove(id), "removed a subscription");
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

    public IReadOnlyList<SeedItem> SeedChoices(AgentKind agent)
    {
        return agents.Find(agent).Subscriptions.SeedChoices(FolderOf(state.Accounts.MasterOf(agent)));
    }

    public async Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, IReadOnlyList<string>? sources = null, bool sharedMemory = true)
    {
        var from = SourcesOf(sources ?? [], null);
        var result = state.Accounts.AddWithFolder(agent, name, DateTimeOffset.UtcNow);
        if (!result.IsOk) return result;

        var added = result.Value!.Accounts[^1];
        if (!sharedMemory) result = result.Value.SetSharedMemory(added.Id, false);
        var folder = state.Paths.FolderFor(agent, added.Id);
        var source = FolderOf(state.Accounts.MasterOf(agent));
        var target = new TransferFolder(added.Id, folder, agents.Find(agent).Portable);
        await Task.Run(() => Fill(agents.Find(agent).Subscriptions, source, items, from, target, BackupFolderFor(added)));
        afterCopy?.Invoke(agent, folder);
        return Save(result,
            $"added a subscription ({AgentKinds.Code(agent)}, {items.Count} items to copy, {from.Count} subscriptions to take from)");
    }

    public Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        var target = id is null ? NewFolder(agent) : TransferFolderOf(Local(id));
        var from = SourcesOf(sources, id);
        return Task.Run(() => SubscriptionTransfer.Preview(from, target, kinds, IsReserved, id is not null));
    }

    public async Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        var account = Local(id);
        var target = TransferFolderOf(account);
        var from = SourcesOf(sources, id);
        var backup = BackupFolderFor(account);
        var report = await Task.Run(() => SubscriptionTransfer.Apply(from, target, kinds, backup, IsReserved));
        afterCopy?.Invoke(account.Agent, target.Home);
        logger.LogInformation(
            "accounts: copied from {Sources} subscriptions into a {Agent} one: {Count} entries written",
            from.Count, AgentKinds.Code(account.Agent), report.Changes.Count(change => !change.Skipped));
        return report;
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

    private TransferFolder TransferFolderOf(Account account)
    {
        return new TransferFolder(account.Id, FolderOf(account), agents.Find(account.Agent).Portable);
    }

    /// <summary>A folder that is not there, with the agent's stores: what a new subscription of the agent would take.</summary>
    private TransferFolder NewFolder(AgentKind agent)
    {
        return new TransferFolder("", Path.Combine(state.Paths.SyncBackupsDir, $"none-{Guid.NewGuid():N}"),
            agents.Find(agent).Portable);
    }

    /// <summary>The sources' folders, in the order given, each once.</summary>
    /// <exception cref="ArgumentException">A source is no subscription of this machine, or is the target.</exception>
    private List<TransferFolder> SourcesOf(IReadOnlyList<string> sources, string? targetId)
    {
        if (targetId is not null && sources.Contains(targetId))
            throw new ArgumentException("A subscription cannot take from itself.");

        return sources.Distinct(StringComparer.Ordinal).Select(Local).Select(TransferFolderOf).ToList();
    }

    /// <summary>
    ///     An MCP server under the shared memory's name is never copied: the tray writes its own into the folders that
    ///     are connected, and one of the person's own would take that name.
    /// </summary>
    private static bool IsReserved(PortableItem item)
    {
        return item is PortableServer { Name: MemoryLink.ServerName };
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
        return direction == SyncDirection.FromMaster
            ? (agents.Find(account.Agent).Subscriptions, masterFolder, folder, account)
            : (agents.Find(account.Agent).Subscriptions, folder, masterFolder, master);
    }

    private AccountsChange Save(AccountsChange result, string done)
    {
        if (!result.IsOk) return result;

        state.UpdateAccounts(result.Value!);
        logger.LogInformation("accounts: {Done}", done);
        return result;
    }

    /// <summary>
    ///     The master's items, then the skills, rules and MCP servers of the other subscriptions chosen. A folder left
    ///     from a removed subscription keeps what it has; a new one that fails to fill is removed again.
    /// </summary>
    private void Fill(IAgentSubscriptions subscriptions, string source, IReadOnlyCollection<SeedItem> items,
        IReadOnlyList<TransferFolder> from, TransferFolder target, string backupFolder)
    {
        var folder = target.Home;
        var existed = Directory.Exists(folder);
        try
        {
            subscriptions.Seed(source, folder, items, cli);
            if (from.Count > 0)
                SubscriptionTransfer.Apply(from, target, NewFolderKinds, backupFolder, IsReserved, false);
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
