namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What a merge did (<c>toolkit.enable</c>).</summary>
/// <param name="Done">False when a conflict was left without a choice: nothing was written and the toolkit stays as it was.</param>
/// <param name="Conflicts">The conflicts still open: on a refusal, the ones to choose for.</param>
public sealed record ToolkitMergeResult(bool Done, IReadOnlyList<ToolkitConflictInfo> Conflicts)
{
    /// <summary>The toolkit after the merge.</summary>
    public ToolkitInfo? Info { get; init; }
}
