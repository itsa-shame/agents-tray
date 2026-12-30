using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>A recorded change of the shared toolkit's set (docs/toolkit-history/PLAN.md, T2).</summary>
/// <param name="Id">Sorts as the records were made: <c>yyyyMMdd-HHmmss-fff-nnn</c>, UTC.</param>
/// <param name="Entries">In key order; none for a change of the toolkit itself (turned off).</param>
public sealed record HistoryRecord(string Id, DateTimeOffset Time, ToolkitHistoryCause Cause, IReadOnlyList<HistoryEntry> Entries)
{
    /// <summary>The names of the folders the entries came from, by folder id, as they were then.</summary>
    public IReadOnlyDictionary<string, FolderLabel> Folders { get; init; } = new Dictionary<string, FolderLabel>();
}
