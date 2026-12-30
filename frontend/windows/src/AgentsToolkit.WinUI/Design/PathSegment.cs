namespace AgentsToolkit.WinUI.Design;

/// <summary>One command of SVG path data with its numbers (arc flags as 0 or 1).</summary>
public sealed record PathSegment(char Command, IReadOnlyList<double> Args);