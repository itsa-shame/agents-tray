namespace AgentsToolkit.WinUI.Common.Text;

/// <summary>A block of a Markdown text (<see cref="Markdown.Parse" />).</summary>
/// <param name="Level">A heading's level from 1; a list item's depth from 0.</param>
/// <param name="Marker">What stands before a list item: "•", "1.", "☐", "☑".</param>
public sealed record MarkdownBlock(MarkdownBlockKind Kind, IReadOnlyList<MarkdownInline> Inlines, int Level = 0,
    string Marker = "")
{
    /// <summary>The block's words without their look.</summary>
    public string Text => string.Concat(Inlines.Select(inline => inline.Text));
}
