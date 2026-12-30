namespace AgentsToolkit.WinUI.Common.Text;

public enum MarkdownBlockKind
{
    Paragraph,
    Heading,
    ListItem,
    Quote,

    /// <summary>Lines shown as they are, in the fixed-width font: a fenced block, or a table with its columns lined up.</summary>
    Code,

    /// <summary>A line across.</summary>
    Rule
}
