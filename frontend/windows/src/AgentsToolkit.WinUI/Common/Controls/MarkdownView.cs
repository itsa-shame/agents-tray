using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A Markdown text as a person reads it (<see cref="Text.Markdown" />), in one selectable flow. The text set is its
///     automation name, so a test reads it as any other. Built anew when the text or the theme changes; while it is
///     collapsed nothing is built.
/// </summary>
public sealed partial class MarkdownView : UserControl
{
    private const string Mono = "Cascadia Mono, Consolas";
    private const double ListIndent = 18;
    private const double BlockGap = 8;

    /// <summary>A heading's size over the body's, from the first level down.</summary>
    private static readonly double[] HeadingGrowth = [8, 5, 2, 1, 0, 0];

    private readonly RichTextBlock _flow = new() { IsTextSelectionEnabled = true, TextWrapping = TextWrapping.Wrap };
    private string? _built;
    private string _markdown = "";

    public MarkdownView()
    {
        Content = _flow;
        ActualThemeChanged += (_, _) => Build(true);
        RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => Build(false));
    }

    public string Markdown
    {
        get => _markdown;
        set
        {
            _markdown = value ?? "";
            AutomationProperties.SetName(this, _markdown);
            Build(false);
        }
    }

    private void Build(bool again)
    {
        if (Visibility != Visibility.Visible || (!again && _built == _markdown)) return;

        _built = _markdown;
        _flow.FontSize = Size("SizeBody");
        _flow.Foreground = ThemeResources.Brush("TextPrimaryBrush");
        _flow.Blocks.Clear();
        foreach (var block in Common.Text.Markdown.Parse(_markdown)) _flow.Blocks.Add(Paragraph(block));
    }

    private static Paragraph Paragraph(MarkdownBlock block)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, BlockGap) };
        switch (block.Kind)
        {
            case MarkdownBlockKind.Heading:
                paragraph.FontSize = Size("SizeBody") + HeadingGrowth[Math.Clamp(block.Level, 1, HeadingGrowth.Length) - 1];
                paragraph.FontWeight = FontWeights.SemiBold;
                paragraph.Margin = new Thickness(0, BlockGap / 2, 0, BlockGap);
                break;
            case MarkdownBlockKind.ListItem:
                paragraph.Margin = new Thickness(ListIndent * (block.Level + 1), 0, 0, BlockGap / 2);
                paragraph.TextIndent = -ListIndent;
                paragraph.Inlines.Add(new Run { Text = block.Marker + "\u2002" });
                break;
            case MarkdownBlockKind.Quote:
                paragraph.Margin = new Thickness(ListIndent, 0, 0, BlockGap);
                paragraph.Foreground = ThemeResources.Brush("TextSecondaryBrush");
                break;
            case MarkdownBlockKind.Code:
                paragraph.Margin = new Thickness(ListIndent / 2, 0, 0, BlockGap);
                break;
            case MarkdownBlockKind.Rule:
                paragraph.Foreground = ThemeResources.Brush("TextTertiaryBrush");
                paragraph.Inlines.Add(new Run { Text = new string('─', 24) });
                break;
        }

        foreach (var inline in block.Inlines) Add(paragraph, inline);
        return paragraph;
    }

    private static void Add(Paragraph paragraph, MarkdownInline inline)
    {
        var lines = inline.Text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0) paragraph.Inlines.Add(new LineBreak());
            var run = new Run { Text = lines[index] };
            if (inline.IsBold) run.FontWeight = FontWeights.SemiBold;
            if (inline.IsItalic) run.FontStyle = Windows.UI.Text.FontStyle.Italic;
            if (inline.IsCode)
            {
                run.FontFamily = new FontFamily(Mono);
                run.FontSize = Size("SizeCaption");
                run.Foreground = ThemeResources.Brush("TextSecondaryBrush");
            }

            if (inline.Url is { } url)
            {
                var link = new Hyperlink { NavigateUri = new Uri(url) };
                link.Inlines.Add(run);
                paragraph.Inlines.Add(link);
            }
            else
            {
                paragraph.Inlines.Add(run);
            }
        }
    }

    private static double Size(string key)
    {
        return Application.Current.Resources.TryGetValue(key, out var value) && value is double size ? size : 14;
    }
}
