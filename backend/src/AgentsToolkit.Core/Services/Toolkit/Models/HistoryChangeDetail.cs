namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>A recorded change with each of its entries' diffs (docs/toolkit-history/PLAN.md, T7).</summary>
/// <param name="CanUndo">
///     The toolkit is on, the change is one an undo applies to (not the history's start or the toolkit turned off), and
///     at least one entry is still as the change left it.
/// </param>
public sealed record HistoryChangeDetail(HistoryRecord Record, IReadOnlyList<HistoryEntryDetail> Entries, bool CanUndo);
