namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A page of the toolkit's history, the newest change first.</summary>
public sealed record ToolkitHistoryPageInfo(IReadOnlyList<ToolkitHistoryRecordInfo> Records)
{
    /// <summary>The cursor of the next page (<c>before</c>); null on the last one.</summary>
    public string? Next { get; init; }
}
