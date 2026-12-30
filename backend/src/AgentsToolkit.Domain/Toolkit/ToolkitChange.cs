namespace AgentsToolkit.Domain.Toolkit;

/// <summary>One entry a merge would change in a folder.</summary>
public sealed record ToolkitChange(ToolkitKind Kind, string Name, ToolkitChangeKind Change)
{
    /// <summary>Why it would not be written there after all; null when it would.</summary>
    public NotHereReason? NotHere { get; init; }

    /// <summary>What the folder's agent would not honour of it.</summary>
    public IReadOnlyList<ToolkitNote> Notes { get; init; } = [];
}
