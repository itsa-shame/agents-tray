namespace AgentsToolkit.Domain.Toolkit;

/// <summary>
///     How one text of an entry changed (docs/toolkit-history/PLAN.md, T7): its lines, or for a binary file its
///     sizes.
/// </summary>
/// <param name="Name">The file's path in a skill, the agent's format for its own text, else the part's name.</param>
public sealed record ToolkitTextDiff(ToolkitTextKind Kind, string Name, ToolkitHistoryChange Change)
{
    public IReadOnlyList<ToolkitDiffHunk> Hunks { get; init; } = [];

    /// <summary>A file that is no text: only its sizes are told.</summary>
    public bool Binary { get; init; }

    /// <summary>The binary file's size before, in bytes; null when it was not there.</summary>
    public long? OldSize { get; init; }

    /// <summary>The binary file's size after, in bytes; null when it is gone.</summary>
    public long? NewSize { get; init; }

    /// <summary>The lines are the same; only their endings, or the ending of the last one, changed.</summary>
    public bool OnlyLineEndings { get; init; }
}
