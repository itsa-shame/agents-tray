using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Planning;

/// <summary>What a pass decided for one entry, before the folders' actions follow from it.</summary>
/// <param name="Current">The set's value before the pass; null when it had none.</param>
/// <param name="Value">The set's value after it; null when the entry is not (or no longer) in the set.</param>
/// <param name="Variants">The options of an open conflict; null when the entry was decided.</param>
public sealed record KeyDecision(
    ToolkitKey Key,
    IReadOnlyList<FolderLook> Looks,
    ToolkitItem? Current,
    ToolkitItem? Value,
    IReadOnlyList<ConflictVariant>? Variants)
{
    /// <summary>The folders whose removal the pass took for this entry (a mass removal is counted from them).</summary>
    public IReadOnlyList<string> RemovedBy { get; init; } = [];

    /// <summary>Left as it is while a conflict about it is open elsewhere (a mass removal).</summary>
    public bool Frozen { get; init; }

    public bool IsConflict => Variants is not null;
}
