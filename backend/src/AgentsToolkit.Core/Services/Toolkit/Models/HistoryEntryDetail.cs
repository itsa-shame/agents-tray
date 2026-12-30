using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>One entry of a recorded change, with what changed in it (docs/toolkit-history/PLAN.md, T5–T7).</summary>
/// <param name="Texts">The parts that differ between the values before and after the change.</param>
/// <param name="CanRestore">The value after the change can be put back: the toolkit is on and the value is kept.</param>
/// <param name="InUndo">An undo of the change takes this entry: the set still holds the value the change left.</param>
public sealed record HistoryEntryDetail(
    HistoryEntry Entry,
    IReadOnlyList<ToolkitTextDiff> Texts,
    bool CanRestore,
    bool InUndo);
