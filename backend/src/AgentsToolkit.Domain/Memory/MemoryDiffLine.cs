namespace AgentsToolkit.Domain.Memory;

/// <summary>A line of what a version of a page changed (<c>memory.pageDiff</c>), without its line ending.</summary>
public sealed record MemoryDiffLine(MemoryDiffLineKind Kind, string Text);
