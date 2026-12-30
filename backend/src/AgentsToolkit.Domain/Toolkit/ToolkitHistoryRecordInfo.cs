namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A recorded change of the shared toolkit's set (docs/protocol/types.md, ToolkitHistoryRecordInfo).</summary>
/// <param name="Id">Names the change in <c>toolkit.change</c>, <c>toolkit.restore</c> and <c>toolkit.undo</c>.</param>
/// <param name="Entries">By kind, then by name; none when the toolkit was turned off.</param>
public sealed record ToolkitHistoryRecordInfo(
    string Id,
    DateTimeOffset Time,
    ToolkitHistoryCause Cause,
    IReadOnlyList<ToolkitHistoryEntryInfo> Entries)
{
    /// <summary>The folders the entries came from, with their names then.</summary>
    public IReadOnlyList<ToolkitHistoryFolder> Folders { get; init; } = [];
}
