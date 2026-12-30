namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>A page of the history, the newest record first (docs/toolkit-history/PLAN.md, T9).</summary>
/// <param name="Next">The cursor of the next page: its records are older than this id; null on the last page.</param>
public sealed record HistoryPage(IReadOnlyList<HistoryRecord> Records, string? Next)
{
    public static HistoryPage Empty { get; } = new([], null);
}
