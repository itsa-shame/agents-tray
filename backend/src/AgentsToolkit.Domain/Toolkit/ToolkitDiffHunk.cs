namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A run of changed lines with the unchanged lines around it.</summary>
/// <param name="OldStart">The first line's number in the text before, from 1.</param>
/// <param name="NewStart">The first line's number in the text after, from 1.</param>
public sealed record ToolkitDiffHunk(int OldStart, int NewStart, IReadOnlyList<ToolkitDiffLine> Lines);
