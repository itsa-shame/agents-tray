namespace AgentsToolkit.WinUI.Common.Text;

/// <summary>A stretch of a Markdown line in one look.</summary>
/// <param name="Url">Where a link leads; null for text that is none.</param>
public sealed record MarkdownInline(string Text, bool IsBold = false, bool IsItalic = false, bool IsCode = false,
    string? Url = null);
