namespace AgentsToolkit.WinUI.Components.Toolkit.Models;

/// <summary>
///     A line of an entry's diff as the history's sheet shows it (docs/toolkit-history/PLAN.md, T7): a part's heading,
///     a changed or unchanged line with its sign, or a note (a binary file's sizes, line endings, a gap between hunks).
/// </summary>
public sealed class ToolkitDiffRow(string text, bool isHeader = false, bool isAdded = false, bool isRemoved = false)
{
    public string Text { get; } = text;

    public bool IsHeader { get; } = isHeader;

    public bool IsAdded { get; } = isAdded;

    public bool IsRemoved { get; } = isRemoved;

    /// <summary>The line's place in the diff, from 0.</summary>
    public int Index { get; init; }

    /// <summary><c>toolkit-diff-line:&lt;index&gt;</c>.</summary>
    public string AutomationId => $"toolkit-diff-line:{Index}";
}
