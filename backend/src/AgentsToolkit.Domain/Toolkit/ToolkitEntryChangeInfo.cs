namespace AgentsToolkit.Domain.Toolkit;

/// <summary>One entry of a recorded change, with what changed in it.</summary>
public sealed record ToolkitEntryChangeInfo(ToolkitKind Kind, string Name, ToolkitHistoryChange Change)
{
    /// <summary>The parts of the entry that differ before and after the change.</summary>
    public IReadOnlyList<ToolkitTextDiff> Texts { get; init; } = [];

    /// <summary>Its value after the change can be put back (<c>toolkit.restore</c>).</summary>
    public bool CanRestore { get; init; }

    /// <summary>An undo of the change (<c>toolkit.undo</c>) takes it: the set still holds what the change left.</summary>
    public bool InUndo { get; init; }
}
