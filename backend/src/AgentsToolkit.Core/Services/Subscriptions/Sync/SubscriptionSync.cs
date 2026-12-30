using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     Compares and copies items from one subscription's folder into another's: a new folder takes what it lacks
///     (<see cref="Seed" />); a sync with the master makes the target a mirror of the source for the chosen items
///     (<see cref="Mirror" />), what it replaces or removes copied to a backup folder first. Only plain copies, never
///     links: Codex replaces config.toml when it writes it, and an agent's SQLite state cannot be shared.
/// </summary>
public static class SubscriptionSync
{
    private const int MaxFiles = 5_000;
    private const long MaxBytes = 200L * 1024 * 1024;

    /// <summary>What a mirror of the items would change in <paramref name="target" />, by item, then by path.</summary>
    /// <exception cref="IOException">An item cannot be read, or there is too much to compare.</exception>
    public static IReadOnlyList<SyncChange> Compare(IReadOnlyList<SyncItem> items, string source, string target)
    {
        return Differences(items, source, target, new Budget()).Select(diff => diff.Change).ToList();
    }

    /// <summary>
    ///     Copies what <paramref name="target" /> lacks of the items (a file it has stays, as one kept from a removed
    ///     subscription); creates the folder.
    /// </summary>
    /// <exception cref="IOException">A copy failed, or there is too much to copy.</exception>
    public static SyncReport Seed(IReadOnlyList<SyncItem> items, string source, string target)
    {
        Directory.CreateDirectory(target);
        var budget = new Budget();
        var added = Differences(items, source, target, budget).Where(diff => diff.Change.Kind == SyncChangeKind.Added).ToList();
        foreach (var diff in added) diff.Item.Write(target, diff.Entry, budget.Read(diff.Item, source, diff.Entry));

        return new SyncReport(added.Select(diff => diff.Change).ToList(), null);
    }

    /// <summary>
    ///     Makes <paramref name="target" /> a mirror of <paramref name="source" /> for the items: the source's entries
    ///     added or replacing the target's, the target's own removed. Every entry replaced or removed is copied into
    ///     <paramref name="backupFolder" /> first; a backup that fails changes nothing.
    /// </summary>
    /// <exception cref="IOException">An item cannot be read or written, or there is too much to copy.</exception>
    public static SyncReport Mirror(IReadOnlyList<SyncItem> items, string source, string target,
        string backupFolder)
    {
        var budget = new Budget();
        var diffs = Differences(items, source, target, budget);
        var backedUp = BackUp(diffs, target, backupFolder);
        foreach (var diff in diffs)
            if (diff.Change.Kind == SyncChangeKind.Removed)
                diff.Item.Delete(target, diff.Entry);
            else
                diff.Item.Write(target, diff.Entry, budget.Read(diff.Item, source, diff.Entry));

        return new SyncReport(diffs.Select(diff => diff.Change).ToList(), backedUp ? backupFolder : null);
    }

    /// <returns>Whether anything was backed up.</returns>
    private static bool BackUp(IReadOnlyList<Diff> diffs, string target, string backupFolder)
    {
        var backedUp = false;
        foreach (var diff in diffs.Where(diff => diff.Change.Kind != SyncChangeKind.Added))
        {
            var copy = Path.Combine(backupFolder, diff.Item.BackupPath(diff.Entry));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.WriteAllBytes(copy, diff.Item.Read(target, diff.Entry));
            backedUp = true;
        }

        return backedUp;
    }

    private static List<Diff> Differences(IReadOnlyList<SyncItem> items, string source, string target, Budget budget)
    {
        var diffs = new List<Diff>();
        foreach (var item in items)
        {
            var theirs = item.Entries(source);
            var ours = item.Entries(target).ToHashSet(StringComparer.Ordinal);
            foreach (var entry in theirs)
            {
                if (!ours.Remove(entry))
                {
                    diffs.Add(new Diff(item, entry, SyncChangeKind.Added));
                    budget.Take(0);
                    continue;
                }

                var wanted = item.Read(source, entry);
                var current = item.Read(target, entry);
                budget.Take(wanted.Length + current.Length);
                if (!wanted.AsSpan().SequenceEqual(current)) diffs.Add(new Diff(item, entry, SyncChangeKind.Replaced));
            }

            diffs.AddRange(ours.Order(StringComparer.Ordinal)
                .Select(entry => new Diff(item, entry, SyncChangeKind.Removed)));
        }

        return diffs;
    }

    private sealed record Diff(SyncItem Item, string Entry, SyncChangeKind Kind)
    {
        public SyncChange Change { get; } = new(Item.Seed.Key, Item.DisplayPath(Entry), Kind);
    }

    /// <summary>Stops a copy of a folder that holds far more than settings and skills.</summary>
    private sealed class Budget
    {
        private long _bytes;
        private int _files;

        /// <summary>An entry's contents, counted.</summary>
        public byte[] Read(SyncItem item, string home, string entry)
        {
            var contents = item.Read(home, entry);
            _bytes += contents.Length;
            Check();
            return contents;
        }

        public void Take(long bytes)
        {
            _files++;
            _bytes += bytes;
            Check();
        }

        private void Check()
        {
            if (_files > MaxFiles || _bytes > MaxBytes)
                throw new IOException(
                    $"The items hold more than {MaxFiles} files or {MaxBytes / (1024 * 1024)} MB to compare or copy.");
        }
    }
}
