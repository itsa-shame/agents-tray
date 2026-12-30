using System.Globalization;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.History;

/// <summary>
///     The shared toolkit's history (docs/toolkit-history/PLAN.md, T1–T4, T10) in <c>&lt;data&gt;/toolkit-history</c>:
///     a file per recorded change in <c>records/</c>, the values they name in <c>values/</c>, and <c>head.json</c> with
///     each key's value after the newest record. A record is what differs between the head and the set it is given, so
///     a change whose record was lost is in the next one. Not thread-safe: <see cref="ToolkitSync" /> calls it under its
///     lock.
/// </summary>
/// <param name="labels">The names of a folder by its id; null when they are not known.</param>
public sealed class ToolkitJournal(string root, TimeProvider time, Func<string, FolderLabel?>? labels = null)
{
    /// <summary>How long a record is kept (docs/toolkit-history/PLAN.md, H-U1).</summary>
    public static readonly TimeSpan Kept = TimeSpan.FromDays(30);

    public string Root => root;

    /// <summary>Whether nothing was recorded yet, or since the history was cleared.</summary>
    public bool IsEmpty => !File.Exists(HeadFile);

    private const string Stamp = "yyyyMMdd-HHmmss-fff";

    private readonly JournalValues _values = new(Path.Combine(root, "values"));

    private string HeadFile => Path.Combine(root, "head.json");

    private string RecordsFolder => Path.Combine(root, "records");

    /// <summary>A <see cref="ToolkitHistoryCause.Started" /> record of the set when the journal is empty (T4).</summary>
    /// <returns>The record; null when the journal has one already or the set is empty.</returns>
    /// <exception cref="IOException">The journal cannot be read or written.</exception>
    public HistoryRecord? Start(IReadOnlyDictionary<ToolkitKey, ToolkitItem> set)
    {
        return IsEmpty && set.Count > 0 ? Record(ToolkitHistoryCause.Started, set) : null;
    }

    /// <summary>
    ///     Records what differs between the head and <paramref name="set" /> (T3). An entry whose value only gained an
    ///     agent's own text of what it already said is no change: the head takes it without a record.
    /// </summary>
    /// <param name="removedBy">The folders whose removal took an entry out, by key.</param>
    /// <returns>The record; null when nothing changed.</returns>
    /// <exception cref="IOException">The journal cannot be read or written.</exception>
    public HistoryRecord? Record(ToolkitHistoryCause cause, IReadOnlyDictionary<ToolkitKey, ToolkitItem> set,
        IReadOnlyDictionary<ToolkitKey, IReadOnlyList<string>>? removedBy = null)
    {
        var (last, head) = LoadHead();
        var hashes = set.ToDictionary(pair => pair.Key, pair => _values.Put(pair.Value));
        var entries = Entries(head, hashes, set, removedBy).ToList();
        if (entries.Count == 0)
        {
            if (!SameValues(head, hashes)) SharedFile.WriteAllTextAtomic(HeadFile, RecordJson.WriteHead(last, hashes));
            return null;
        }

        return Save(new HistoryRecord(NextId(last), time.GetUtcNow(), cause, entries) { Folders = Labels(entries) }, hashes);
    }

    /// <summary>A record of the toolkit itself, without entries (turned off); none while the journal is empty.</summary>
    /// <exception cref="IOException">The journal cannot be read or written.</exception>
    public HistoryRecord? Mark(ToolkitHistoryCause cause)
    {
        if (IsEmpty) return null;

        var (last, head) = LoadHead();
        return Save(new HistoryRecord(NextId(last), time.GetUtcNow(), cause, []), head);
    }

    /// <summary>Every record, the newest first.</summary>
    /// <exception cref="IOException">A record cannot be read or is not understood.</exception>
    public IReadOnlyList<HistoryRecord> Records()
    {
        return RecordIds().Reverse().Select(ReadRecord).ToList();
    }

    /// <summary>
    ///     Up to <paramref name="limit" /> records older than the record <paramref name="before" /> (all when null), the
    ///     newest first; only those that changed <paramref name="key" /> when it is given (T9).
    /// </summary>
    /// <exception cref="IOException">A record cannot be read or is not understood.</exception>
    public HistoryPage Page(string? before, int limit, ToolkitKey? key = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);

        var found = new List<HistoryRecord>();
        foreach (var id in RecordIds().Reverse().Where(id => before is null || string.CompareOrdinal(id, before) < 0))
        {
            var record = ReadRecord(id);
            if (key is not null && record.Entries.All(entry => entry.Key != key)) continue;
            if (found.Count == limit) return new HistoryPage(found, found[^1].Id);

            found.Add(record);
        }

        return new HistoryPage(found, null);
    }

    /// <summary>The record of the id; null when there is none.</summary>
    /// <exception cref="IOException">The record cannot be read or is not understood.</exception>
    public HistoryRecord? Find(string id)
    {
        return IsRecordId(id) && File.Exists(RecordFile(id)) ? ReadRecord(id) : null;
    }

    /// <summary>
    ///     Whether <paramref name="current" /> still holds <paramref name="value" />: both absent, or the same value with
    ///     maybe an agent's own text added since (which is no change, <see cref="Record" />).
    /// </summary>
    public static bool Holds(ToolkitItem? value, ToolkitItem? current)
    {
        return value is null ? current is null : current is not null && OnlyNewTexts(value, current);
    }

    /// <summary>The value a record names by its hash; null when it is gone.</summary>
    /// <exception cref="IOException">The value is there but not understood.</exception>
    public ToolkitItem? Value(string hash)
    {
        return _values.Get(hash);
    }

    /// <summary>Removes the records older than <see cref="Kept" />, then the values nothing names (T10).</summary>
    /// <returns>How many records were removed.</returns>
    /// <exception cref="IOException">The journal cannot be read or written.</exception>
    public int Prune(DateTimeOffset now)
    {
        if (IsEmpty) return 0;

        var removed = 0;
        foreach (var id in RecordIds())
            if (now - MadeAt(id) > Kept && SharedFile.TryDelete(RecordFile(id)))
                removed++;

        var kept = new HashSet<string>(LoadHead().Values.Values, StringComparer.Ordinal);
        foreach (var entry in Records().SelectMany(record => record.Entries))
        {
            if (entry.Before is not null) kept.Add(entry.Before);
            if (entry.After is not null) kept.Add(entry.After);
        }

        _values.RemoveExcept(kept);
        return removed;
    }

    /// <summary>Forgets every record and value: the next record starts the history again.</summary>
    public void Clear()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    private IEnumerable<HistoryEntry> Entries(IReadOnlyDictionary<ToolkitKey, string> head,
        IReadOnlyDictionary<ToolkitKey, string> hashes, IReadOnlyDictionary<ToolkitKey, ToolkitItem> set,
        IReadOnlyDictionary<ToolkitKey, IReadOnlyList<string>>? removedBy)
    {
        foreach (var key in head.Keys.Union(hashes.Keys).Order())
        {
            var before = head.GetValueOrDefault(key);
            var after = hashes.GetValueOrDefault(key);
            if (before == after) continue;
            if (before is not null && after is not null && OnlyNewTexts(_values.Get(before), set[key])) continue;

            var change = before is null ? ToolkitHistoryChange.Added
                : after is null ? ToolkitHistoryChange.Removed
                : ToolkitHistoryChange.Changed;
            IReadOnlyList<string> origins = after is not null
                ? set[key].Origin.Length > 0 ? [set[key].Origin] : []
                : removedBy?.GetValueOrDefault(key) ?? [];
            yield return new HistoryEntry(key, change, before, after) { Origins = origins };
        }
    }

    /// <summary>The same value, with an agent's own text added for a format the earlier one had none of.</summary>
    private static bool OnlyNewTexts(ToolkitItem? before, ToolkitItem after)
    {
        return before is not null && before.NeutralHash == after.NeutralHash &&
               before.Natives.All(pair => after.Natives.TryGetValue(pair.Key, out var text) && text == pair.Value);
    }

    private static bool SameValues(IReadOnlyDictionary<ToolkitKey, string> one, IReadOnlyDictionary<ToolkitKey, string> other)
    {
        return one.Count == other.Count && one.All(pair => other.GetValueOrDefault(pair.Key) == pair.Value);
    }

    private Dictionary<string, FolderLabel> Labels(IEnumerable<HistoryEntry> entries)
    {
        var found = new Dictionary<string, FolderLabel>(StringComparer.Ordinal);
        if (labels is null) return found;

        foreach (var id in entries.SelectMany(entry => entry.Origins).Distinct(StringComparer.Ordinal))
            if (labels(id) is { } label)
                found[id] = label;

        return found;
    }

    /// <summary>The record first, the head after it: a head behind its records is brought up at the next load.</summary>
    private HistoryRecord Save(HistoryRecord record, IReadOnlyDictionary<ToolkitKey, string> values)
    {
        SharedFile.WriteAllTextAtomic(RecordFile(record.Id), RecordJson.Write(record));
        SharedFile.WriteAllTextAtomic(HeadFile, RecordJson.WriteHead(record.Id, values));
        return record;
    }

    /// <summary>The head, with the records written after it (a write cut off before the head) applied.</summary>
    private (string? Last, IReadOnlyDictionary<ToolkitKey, string> Values) LoadHead()
    {
        if (IsEmpty) return (null, new Dictionary<ToolkitKey, string>());

        var (last, values) = ReadHead();
        foreach (var id in RecordIds().Where(id => last is null || string.CompareOrdinal(id, last) > 0))
        {
            foreach (var entry in ReadRecord(id).Entries)
                if (entry.After is null) values.Remove(entry.Key);
                else values[entry.Key] = entry.After;

            last = id;
        }

        return (last, values);
    }

    private (string? Last, Dictionary<ToolkitKey, string> Values) ReadHead()
    {
        try
        {
            return RecordJson.ReadHead(SharedFile.ReadAllText(HeadFile));
        }
        catch (FormatException error)
        {
            throw new IOException($"The toolkit's history in {root} is not understood: {error.Message}", error);
        }
    }

    private HistoryRecord ReadRecord(string id)
    {
        try
        {
            return RecordJson.Read(SharedFile.ReadAllText(RecordFile(id)));
        }
        catch (FormatException error)
        {
            throw new IOException($"The toolkit's history record {id} is not understood: {error.Message}", error);
        }
    }

    /// <summary>The records' ids, the oldest first; another file in the folder is not a record.</summary>
    private IEnumerable<string> RecordIds()
    {
        return Directory.Exists(RecordsFolder)
            ? Directory.EnumerateFiles(RecordsFolder, "*.json").Select(Path.GetFileNameWithoutExtension)
                .OfType<string>().Where(IsRecordId).Order(StringComparer.Ordinal).ToList()
            : [];
    }

    private static bool IsRecordId(string name)
    {
        return name.Length == Stamp.Length + 4 && name[Stamp.Length] == '-' &&
               name[(Stamp.Length + 1)..].All(char.IsAsciiDigit) &&
               DateTime.TryParseExact(name[..Stamp.Length], Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    private static DateTimeOffset MadeAt(string id)
    {
        var made = DateTime.ParseExact(id[..Stamp.Length], Stamp, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        return new DateTimeOffset(made, TimeSpan.Zero);
    }

    /// <summary>The time's id, or the one after <paramref name="last" /> when the clock is not past it.</summary>
    private string NextId(string? last)
    {
        var id = time.GetUtcNow().UtcDateTime.ToString(Stamp, CultureInfo.InvariantCulture) + "-000";
        if (last is null || string.CompareOrdinal(id, last) > 0) return id;

        var counter = int.Parse(last[(Stamp.Length + 1)..], CultureInfo.InvariantCulture) + 1;
        return $"{last[..Stamp.Length]}-{counter.ToString("D3", CultureInfo.InvariantCulture)}";
    }

    private string RecordFile(string id)
    {
        return Path.Combine(RecordsFolder, id + ".json");
    }
}
