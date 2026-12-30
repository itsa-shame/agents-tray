namespace AgentsToolkit.Domain.Toolkit;

/// <summary>
///     What a merge would do, nothing written (<c>toolkit.mergePreview</c>): the toolkit's first one, or a subscription
///     joining it (docs/shared-toolkit/PLAN.md, U2, K9).
/// </summary>
public sealed record ToolkitPreviewInfo
{
    /// <summary>The conflicts a choice must settle before the merge writes anything.</summary>
    public IReadOnlyList<ToolkitConflictInfo> Conflicts { get; init; } = [];

    /// <summary>What each folder would get, by folder; a folder with nothing to change is not listed.</summary>
    public IReadOnlyList<ToolkitFolderChanges> Changes { get; init; } = [];

    /// <summary>The folders left out, each with why (<see cref="ToolkitFolderInfo.Unread" />).</summary>
    public IReadOnlyList<ToolkitFolderInfo> Unread { get; init; } = [];
}
