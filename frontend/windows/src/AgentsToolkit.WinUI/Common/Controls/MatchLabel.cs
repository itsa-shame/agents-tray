using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A text a search can mark: the accent area behind it while <see cref="IsMatch" /> is set. It hugs its text
///     (left-aligned), so the mark covers only the words; <see cref="Wrap" /> lets it run over lines (help texts).
/// </summary>
public sealed partial class MatchLabel : Grid
{
    private readonly TextBlock _text = new();
    private bool _isMatch;
    private bool _wrap;

    public MatchLabel()
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        CornerRadius = new CornerRadius(2);
        Children.Add(_text);
        Restyle();
    }

    public string Text
    {
        get => _text.Text;
        set => _text.Text = value ?? "";
    }

    public bool IsMatch
    {
        get => _isMatch;
        set
        {
            _isMatch = value;
            Restyle();
        }
    }

    /// <summary>The text's style (TypeBody, SectionTitle, TypeCaption…).</summary>
    public Style? TextStyle
    {
        get => _text.Style;
        set
        {
            _text.Style = value;
            ApplyWrap();
        }
    }

    /// <summary>Runs over as many lines as it needs instead of ending in "…".</summary>
    public bool Wrap
    {
        get => _wrap;
        set
        {
            _wrap = value;
            ApplyWrap();
        }
    }

    private void ApplyWrap()
    {
        if (!_wrap) return;

        _text.TextWrapping = TextWrapping.Wrap;
        _text.MaxLines = 0;
        _text.TextTrimming = TextTrimming.None;
    }

    private void Restyle()
    {
        Background = ThemeResources.Brush(_isMatch ? "AccentAreaBrush" : "ClearBrush");
    }
}
