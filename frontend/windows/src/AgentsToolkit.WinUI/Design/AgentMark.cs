namespace AgentsToolkit.WinUI.Design;

/// <summary>An agent's mark: absolute M L C Z path data (<see cref="SvgPathData.Simplify" />) and its own colour, if any.</summary>
/// <param name="Brand">The mark's colour; null draws it in the theme's text colour (white on dark, black on light).</param>
public sealed record AgentMark(string PathData, Rgba? Brand);