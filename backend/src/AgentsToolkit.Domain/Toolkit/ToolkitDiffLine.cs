namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A line of a diff, without its line ending.</summary>
public sealed record ToolkitDiffLine(ToolkitDiffLineKind Kind, string Text);
