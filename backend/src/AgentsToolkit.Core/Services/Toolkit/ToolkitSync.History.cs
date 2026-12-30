using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.History;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit;

/// <summary>
///     The toolkit's history through its sync (docs/toolkit-history/PLAN.md, T5–T9): reading it, and putting values
///     back, each under the passes' lock. A value put back is a change of the set the user made: it is recorded, then
///     an ordinary pass writes it into the folders, where a folder edited meanwhile meets it as a conflict.
/// </summary>
public sealed partial class ToolkitSync
{
    /// <summary>A page of the history; empty without one.</summary>
    /// <exception cref="IOException">A record cannot be read.</exception>
    public HistoryPage History(string? before, int limit, ToolkitKey? key = null)
    {
        lock (_gate)
        {
            return journal?.Page(before, limit, key) ?? HistoryPage.Empty;
        }
    }

    /// <summary>One recorded change with its diffs; null when there is no such record.</summary>
    /// <exception cref="IOException">The record, a value it names or the set cannot be read.</exception>
    public HistoryChangeDetail? Change(string id)
    {
        lock (_gate)
        {
            if (journal?.Find(id) is not { } record) return null;

            var on = files.Exists;
            var set = on ? files.Load().Set : new Dictionary<ToolkitKey, ToolkitItem>();
            var entries = record.Entries.Select(entry =>
            {
                var (before, after) = (ValueOf(entry.Before), ValueOf(entry.After));
                var restorable = on && (entry.After is null || after is not null);
                var inUndo = on && Undoable(record.Cause) && (entry.Before is null || before is not null) &&
                             ToolkitJournal.Holds(after, set.GetValueOrDefault(entry.Key));
                return new HistoryEntryDetail(entry, EntryDiff.Of(before, after), restorable, inUndo);
            }).ToList();
            return new HistoryChangeDetail(record, entries, entries.Any(entry => entry.InUndo));
        }
    }

    /// <summary>Puts back the entry's value after the change <paramref name="id" />, then a pass (T5).</summary>
    /// <exception cref="InvalidOperationException">The toolkit is off, or has no history.</exception>
    /// <exception cref="KeyNotFoundException">The change, or the entry in it, is not in the history.</exception>
    /// <exception cref="IOException">The value is no longer kept, or the toolkit's files cannot be read or written.</exception>
    public ToolkitRestoreResult Restore(IReadOnlyList<IToolkitFolder> folders, string id, ToolkitKey key)
    {
        lock (_gate)
        {
            var record = RecordOn(id);
            var entry = record.Entries.FirstOrDefault(entry => entry.Key == key)
                        ?? throw new KeyNotFoundException($"The change {id} did not change {key}.");
            var value = entry.After is null ? null : Kept(entry.After);
            return Put(folders, ToolkitHistoryCause.Restore, new Dictionary<ToolkitKey, ToolkitItem?> { [key] = value }, []);
        }
    }

    /// <summary>
    ///     Puts back each entry's value before the change <paramref name="id" /> where the set still holds what the change
    ///     left, then a pass (T6); the other entries are left as they are.
    /// </summary>
    /// <exception cref="InvalidOperationException">The toolkit is off, has no history, or the record is no change.</exception>
    /// <exception cref="KeyNotFoundException">The change is not in the history.</exception>
    /// <exception cref="IOException">The toolkit's files cannot be read or written.</exception>
    public ToolkitRestoreResult Undo(IReadOnlyList<IToolkitFolder> folders, string id)
    {
        lock (_gate)
        {
            var record = RecordOn(id);
            if (!Undoable(record.Cause))
                throw new InvalidOperationException($"The record {id} is no change that can be undone.");

            var set = files.Load().Set;
            var values = new Dictionary<ToolkitKey, ToolkitItem?>();
            var left = new List<ToolkitKey>();
            foreach (var entry in record.Entries)
            {
                var before = ValueOf(entry.Before);
                if (!ToolkitJournal.Holds(ValueOf(entry.After), set.GetValueOrDefault(entry.Key)) ||
                    (entry.Before is not null && before is null))
                    left.Add(entry.Key);
                else
                    values[entry.Key] = before;
            }

            return Put(folders, ToolkitHistoryCause.Undo, values, left);
        }
    }

    /// <summary>The values into the set, recorded, then a pass; called while holding <see cref="_gate" />.</summary>
    private ToolkitRestoreResult Put(IReadOnlyList<IToolkitFolder> folders, ToolkitHistoryCause cause,
        IReadOnlyDictionary<ToolkitKey, ToolkitItem?> values, IReadOnlyList<ToolkitKey> left)
    {
        var state = files.Load();
        var changed = values.ToDictionary(pair => pair.Key, pair => pair.Value is null ? null : pair.Value with { Origin = "" });
        var set = state.Set.ToDictionary();
        foreach (var (key, item) in changed)
            if (item is null) set.Remove(key);
            else set[key] = item;

        WithJournal(history => history.Start(state.Set));
        files.Save(state with { Set = set }, changed);
        WithJournal(history => history.Record(cause, set));
        return new ToolkitRestoreResult(RunLocked(folders, null, false, ToolkitHistoryCause.Pass), left);
    }

    private HistoryRecord RecordOn(string id)
    {
        if (journal is null) throw new InvalidOperationException("The toolkit has no history here.");
        if (!files.Exists) throw new InvalidOperationException("The shared toolkit is off: nothing can be put back.");

        return journal.Find(id) ?? throw new KeyNotFoundException($"The history has no change {id}.");
    }

    private ToolkitItem Kept(string hash)
    {
        return ValueOf(hash) ?? throw new IOException("That version is no longer kept in the history.");
    }

    private ToolkitItem? ValueOf(string? hash)
    {
        return hash is null ? null : journal?.Value(hash);
    }

    private static bool Undoable(ToolkitHistoryCause cause)
    {
        return cause is not (ToolkitHistoryCause.Started or ToolkitHistoryCause.Off);
    }
}
