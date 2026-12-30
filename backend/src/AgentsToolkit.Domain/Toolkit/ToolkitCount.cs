namespace AgentsToolkit.Domain.Toolkit;

/// <summary>How many entries of a kind the toolkit's set holds.</summary>
public sealed record ToolkitCount(ToolkitKind Kind, int Count);
