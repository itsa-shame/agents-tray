using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Sync;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Folders;

/// <summary>
///     The copies between subscription folders, the same for every agent (<see cref="SubscriptionSync" />); an agent names its
///     items and what the tray keeps in a folder (<see cref="Prepare" />).
/// </summary>
public abstract class FolderSubscriptions : IAgentSubscriptions
{
    public abstract string MainFolder { get; }

    public abstract IReadOnlyList<SyncItem> Items { get; }

    public IReadOnlyList<SeedItem> SeedItems => Items.Select(item => item.Seed).ToList();

    /// <summary>The items the main folder has to copy.</summary>
    public IReadOnlyList<SeedItem> SeedChoices()
    {
        return SeedChoices(MainFolder);
    }

    public IReadOnlyList<SeedItem> SeedChoices(string source)
    {
        return Items.Where(item => Has(item, source)).Select(item => item.Seed).ToList();
    }

    /// <summary>A new folder with the chosen items of the main folder (<see cref="Seed(string, string, IReadOnlyCollection{SeedItem}, TrayCli)" />).</summary>
    public IReadOnlyList<SeedItem> Seed(string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli)
    {
        return Seed(MainFolder, folder, items, cli);
    }

    public IReadOnlyList<SeedItem> Seed(string source, string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli)
    {
        var report = SubscriptionSync.Seed(Chosen(items), source, folder);
        Prepare(folder, cli);
        var copied = report.Changes.Select(change => change.ItemKey).ToHashSet(StringComparer.Ordinal);
        return SeedItems.Where(item => copied.Contains(item.Key)).ToList();
    }

    public IReadOnlyList<SyncChange> Compare(string source, string target, IReadOnlyCollection<SeedItem> items)
    {
        return SubscriptionSync.Compare(Chosen(items), source, target);
    }

    public SyncReport Mirror(string source, string target, IReadOnlyCollection<SeedItem> items, string backupFolder,
        TrayCli cli)
    {
        var report = SubscriptionSync.Mirror(Chosen(items), source, target, backupFolder);
        Prepare(target, cli);
        return report;
    }

    /// <summary>
    ///     What the tray keeps in a subscription's folder whatever was copied into it (its status line). Throws
    ///     <see cref="IOException" />.
    /// </summary>
    protected virtual void Prepare(string folder, TrayCli cli)
    {
    }

    /// <summary>The agent's items among those asked for, by key, in the agent's order.</summary>
    private List<SyncItem> Chosen(IReadOnlyCollection<SeedItem> items)
    {
        var keys = items.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        return Items.Where(item => keys.Contains(item.Seed.Key)).ToList();
    }

    private static bool Has(SyncItem item, string source)
    {
        try
        {
            return item.Entries(source).Count > 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
