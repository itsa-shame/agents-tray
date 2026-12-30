using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.History;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Toolkit;

/// <summary>
///     Runs the shared toolkit's passes over its connected folders (docs/shared-toolkit/PLAN.md, K2, K3): reads every
///     folder, plans with <see cref="ToolkitPlanner" />, writes the set's changes, asks each folder for its writes and
///     removals, and keeps what they answered in the ledger. A folder that cannot be read or reached is left out of the
///     pass and keeps its marks, so it catches up at a later one. One pass at a time. With a <see cref="ToolkitJournal" />,
///     every change of the set is recorded in the history (docs/toolkit-history/PLAN.md, T3, T4); a history that cannot
///     be written is logged and never stops a pass.
/// </summary>
public sealed partial class ToolkitSync(
    ToolkitFiles files,
    TimeProvider time,
    ILogger<ToolkitSync> logger,
    ToolkitJournal? journal = null)
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<ApplyOutcome>> NoOutcomes =
        new Dictionary<string, IReadOnlyList<ApplyOutcome>>();

    private readonly Lock _gate = new();

    /// <summary>What a pass would do now, nothing written.</summary>
    /// <exception cref="IOException">The toolkit's own files cannot be read.</exception>
    /// <param name="fresh">As a first merge: the toolkit's files, if any are left, are not read.</param>
    public ToolkitPreview Preview(IReadOnlyList<IToolkitFolder> folders, IReadOnlyDictionary<string, string>? choices = null,
        bool fresh = false)
    {
        lock (_gate)
        {
            var (snapshots, unread) = ReadAll(folders);
            var plan = ToolkitPlanner.Plan(fresh ? ToolkitState.Empty : files.Load(), snapshots, choices);
            var notes = new Dictionary<string, IReadOnlyList<EntryNotes>>(StringComparer.Ordinal);
            foreach (var folder in folders.Where(folder => !unread.ContainsKey(folder.Id)))
                if (plan.Actions.TryGetValue(folder.Id, out var actions) && actions.Writes.Count > 0)
                    try
                    {
                        notes[folder.Id] = folder.Check(actions.Writes);
                    }
                    catch (IOException error)
                    {
                        unread[folder.Id] = error.Message;
                    }

            var held = snapshots.ToDictionary(snapshot => snapshot.FolderId,
                snapshot => (IReadOnlySet<ToolkitKey>)snapshot.Entries.Keys.ToHashSet(), StringComparer.Ordinal);
            return new ToolkitPreview(plan, notes, unread, held);
        }
    }

    /// <summary>A pass: plans and writes what it decided.</summary>
    /// <param name="merge">
    ///     The first merge or a subscription joining (docs/shared-toolkit/PLAN.md, U2, K9): while a conflict is open
    ///     nothing is written, and the conflicts come back to be chosen.
    /// </param>
    /// <param name="cause">
    ///     What the history says made the change; left out: a merge, a settled conflict when there are choices, else
    ///     an edit in a folder.
    /// </param>
    /// <exception cref="IOException">The toolkit's own files cannot be read or written.</exception>
    public ToolkitPassResult Run(IReadOnlyList<IToolkitFolder> folders, IReadOnlyDictionary<string, string>? choices = null,
        bool merge = false, ToolkitHistoryCause? cause = null)
    {
        lock (_gate)
        {
            return RunLocked(folders, choices, merge, cause ?? CauseOf(merge, choices));
        }
    }

    /// <summary>The set's entries; none when it cannot be read.</summary>
    public IReadOnlyList<ToolkitItem> Entries()
    {
        lock (_gate)
        {
            try
            {
                return [.. files.Load().Set.Values];
            }
            catch (IOException error)
            {
                logger.LogWarning(error, "toolkit: the set could not be read");
                return [];
            }
        }
    }

    /// <summary>Forgets a folder's marks: its subscription was unticked or removed (docs/shared-toolkit/PLAN.md, K9).</summary>
    public void Forget(string folderId)
    {
        lock (_gate)
        {
            var state = files.Load();
            if (!state.Ledger.ContainsKey(folderId)) return;

            var ledger = state.Ledger.Where(pair => pair.Key != folderId).ToDictionary(StringComparer.Ordinal);
            files.Save(state with { Ledger = ledger }, new Dictionary<ToolkitKey, ToolkitItem?>());
        }
    }

    /// <summary>Forgets the set and the ledger before a first merge; the history stays as it is.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            files.Delete();
        }
    }

    /// <summary>
    ///     Forgets the set and the ledger: the toolkit was turned off (docs/shared-toolkit/PLAN.md, K9). The history
    ///     keeps every record and gets one of the turning off (docs/toolkit-history/PLAN.md, H-U3).
    /// </summary>
    public void Disable()
    {
        lock (_gate)
        {
            if (files.Exists) WithJournal(history => history.Start(files.Load().Set));
            WithJournal(history => history.Mark(ToolkitHistoryCause.Off));
            files.Delete();
        }
    }

    /// <summary>Removes the history's records older than its limit (docs/toolkit-history/PLAN.md, H-U1, T10).</summary>
    /// <returns>How many records were removed.</returns>
    /// <exception cref="IOException">The history cannot be read or written.</exception>
    public int PruneHistory()
    {
        lock (_gate)
        {
            return journal?.Prune(time.GetUtcNow()) ?? 0;
        }
    }

    /// <summary>Forgets the history; it starts again from the present set (docs/toolkit-history/PLAN.md, T4, T10).</summary>
    /// <exception cref="IOException">The history or the set cannot be read or written.</exception>
    public void ClearHistory()
    {
        lock (_gate)
        {
            if (journal is null) return;

            journal.Clear();
            if (files.Exists) journal.Start(files.Load().Set);
        }
    }

    /// <summary>A record of the present set when the history has none yet (docs/toolkit-history/PLAN.md, T4).</summary>
    public void StartHistory()
    {
        lock (_gate)
        {
            if (journal is { IsEmpty: true } && files.Exists) WithJournal(history => history.Start(files.Load().Set));
        }
    }

    /// <summary>A pass; called while holding <see cref="_gate" />.</summary>
    private ToolkitPassResult RunLocked(IReadOnlyList<IToolkitFolder> folders, IReadOnlyDictionary<string, string>? choices,
        bool merge, ToolkitHistoryCause cause)
    {
        var (snapshots, unread) = ReadAll(folders);
        var state = files.Load();
        var plan = ToolkitPlanner.Plan(state, snapshots, choices);
        if (merge && plan.Conflicts.Count > 0)
            return new ToolkitPassResult(false, plan.Conflicts, NoOutcomes, unread) { Counts = CountsOf(state.Set) };

        var set = state.Set.ToDictionary();
        foreach (var (key, item) in plan.Set)
            if (item is null) set.Remove(key);
            else set[key] = item;

        // The set first: a pass cut off before the folders are written is completed by the next one.
        WithJournal(history => history.Start(state.Set));
        files.Save(state with { Set = set }, plan.Set);
        if (plan.Set.Count > 0) WithJournal(history => history.Record(cause, set, plan.RemovedBy));

        var outcomes = ApplyAll(folders, plan, unread);
        files.Save(new ToolkitState(set, Ledger(state, plan, outcomes)), new Dictionary<ToolkitKey, ToolkitItem?>());
        var result = new ToolkitPassResult(true, plan.Conflicts, outcomes, unread) { Counts = CountsOf(set) };
        Log(result);
        return result;
    }

    private static ToolkitHistoryCause CauseOf(bool merge, IReadOnlyDictionary<string, string>? choices)
    {
        return merge ? ToolkitHistoryCause.Merge
            : choices is { Count: > 0 } ? ToolkitHistoryCause.Resolve
            : ToolkitHistoryCause.Pass;
    }

    /// <summary>Writes the history; one that cannot be written is logged and the pass goes on.</summary>
    private void WithJournal(Func<ToolkitJournal, HistoryRecord?> write)
    {
        if (journal is null) return;

        try
        {
            write(journal);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "toolkit: the history could not be written");
        }
    }

    private static Dictionary<ToolkitKind, int> CountsOf(IReadOnlyDictionary<ToolkitKey, ToolkitItem> set)
    {
        return ToolkitKey.Kinds.ToDictionary(kind => kind, kind => set.Keys.Count(key => key.Kind == kind));
    }

    private static (List<FolderSnapshot> Snapshots, Dictionary<string, string> Unread) ReadAll(
        IReadOnlyList<IToolkitFolder> folders)
    {
        var snapshots = new List<FolderSnapshot>();
        var unread = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var folder in folders)
            try
            {
                snapshots.Add(folder.Read());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                unread[folder.Id] = error.Message;
            }

        return (snapshots, unread);
    }

    private Dictionary<string, IReadOnlyList<ApplyOutcome>> ApplyAll(IReadOnlyList<IToolkitFolder> folders,
        ToolkitPlan plan, Dictionary<string, string> unread)
    {
        var label = ToolkitBackups.LabelOf(time.GetLocalNow());
        var outcomes = new Dictionary<string, IReadOnlyList<ApplyOutcome>>(StringComparer.Ordinal);
        foreach (var folder in folders.Where(folder => !unread.ContainsKey(folder.Id)))
            if (plan.Actions.TryGetValue(folder.Id, out var actions) && !actions.IsEmpty)
                try
                {
                    outcomes[folder.Id] = folder.Apply(actions, label);
                }
                catch (IOException error)
                {
                    unread[folder.Id] = error.Message;
                }

        return outcomes;
    }

    /// <summary>The ledger after the pass: the plan's own marks, then what each folder answered.</summary>
    private static Dictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>> Ledger(ToolkitState state,
        ToolkitPlan plan, IReadOnlyDictionary<string, IReadOnlyList<ApplyOutcome>> outcomes)
    {
        var ledger = state.Ledger.ToDictionary(pair => pair.Key, pair => pair.Value.ToDictionary(), StringComparer.Ordinal);
        foreach (var (folder, marks) in plan.Marks)
        foreach (var (key, mark) in marks)
            Set(ledger, folder, key, mark);

        foreach (var (folder, done) in outcomes)
        {
            var writes = plan.Actions[folder].Writes.ToDictionary(item => item.Key);
            foreach (var outcome in done)
                switch (outcome.Result)
                {
                    case ApplyResult.Written:
                        Set(ledger, folder, outcome.Key, new LedgerMark(outcome.NativeHash, writes[outcome.Key].NeutralHash));
                        break;
                    case ApplyResult.NotHere:
                        Set(ledger, folder, outcome.Key,
                            new LedgerMark(null, writes[outcome.Key].NeutralHash) { NotHere = outcome.NotHere });
                        break;
                    case ApplyResult.Removed:
                        Set(ledger, folder, outcome.Key, null);
                        break;
                }
        }

        return ledger.Where(pair => pair.Value.Count > 0)
            .ToDictionary(pair => pair.Key, pair => (IReadOnlyDictionary<ToolkitKey, LedgerMark>)pair.Value,
                StringComparer.Ordinal);
    }

    private static void Set(Dictionary<string, Dictionary<ToolkitKey, LedgerMark>> ledger, string folder, ToolkitKey key,
        LedgerMark? mark)
    {
        if (!ledger.TryGetValue(folder, out var marks)) ledger[folder] = marks = [];
        if (mark is null) marks.Remove(key);
        else marks[key] = mark;
    }

    private void Log(ToolkitPassResult result)
    {
        foreach (var (folder, outcomes) in result.Outcomes)
        foreach (var failed in outcomes.Where(outcome => outcome.Result == ApplyResult.Failed))
            logger.LogWarning("toolkit: {Key} could not be written in {Folder}: {Error}", failed.Key, folder, failed.Error);

        foreach (var (folder, error) in result.Unread)
            logger.LogWarning("toolkit: {Folder} was left out of the pass: {Error}", folder, error);

        if (result.Changed > 0 || result.Conflicts.Count > 0)
            logger.LogInformation("toolkit: a pass changed {Changed} entries; {Conflicts} conflicts are open",
                result.Changed, result.Conflicts.Count);
    }
}
