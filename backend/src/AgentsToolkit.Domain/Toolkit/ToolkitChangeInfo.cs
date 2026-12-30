namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A recorded change with the diff of each of its entries (<c>toolkit.change</c>).</summary>
public sealed record ToolkitChangeInfo(ToolkitHistoryRecordInfo Record, IReadOnlyList<ToolkitEntryChangeInfo> Entries)
{
    /// <summary>The change can be undone: the toolkit is on, it is a change, and some entry is still as it left it.</summary>
    public bool CanUndo { get; init; }
}
