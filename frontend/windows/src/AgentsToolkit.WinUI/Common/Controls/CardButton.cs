using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     The card's button: a rounded border (Theme.xaml's template, no visual states of its own) with an optional glyph and
///     text, colours from the theme tokens by <see cref="Kind" />, a hover fill. A button held narrower than its text cuts
///     the text with "…". A disabled button is greyed out. A busy one turns a small ring in its glyph's place and stays
///     clickable.
/// </summary>
public sealed partial class CardButton : Button
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(CardButton), new PropertyMetadata("", (d, _) => ((CardButton)d).Refresh()));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(CardButton), new PropertyMetadata("", (d, _) => ((CardButton)d).Refresh()));

    /// <summary>The icon's box; 12 (the icons' grid) unless a button needs a bigger one, such as the card's gear.</summary>
    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(
        nameof(IconSize), typeof(double), typeof(CardButton),
        new PropertyMetadata(Glyph.DesignSize, (d, e) => ((CardButton)d)._glyph.Size = (double)e.NewValue));

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(ButtonKind), typeof(CardButton),
        new PropertyMetadata(ButtonKind.Standard, (d, _) => ((CardButton)d).Restyle()));

    /// <summary>Something the button started is under way: a turning ring in the glyph's place.</summary>
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(CardButton), new PropertyMetadata(false, (d, _) => ((CardButton)d).Refresh()));

    private const double RingSize = 14;

    private readonly Glyph _glyph = new();
    private readonly ProgressRing _ring = new()
    {
        Width = RingSize, Height = RingSize, MinWidth = RingSize, MinHeight = RingSize, IsActive = false,
        Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _label = new()
        { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 };
    private readonly ShrinkRow _row = new()
        { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    private bool _hovered;

    public CardButton()
    {
        _row.Children.Add(_ring);
        _row.Children.Add(_glyph);
        _row.Children.Add(_label);
        ShrinkRow.SetShrinks(_label, true);
        Content = _row;
        PointerEntered += (_, _) => SetHover(true);
        PointerExited += (_, _) => SetHover(false);
        PointerCanceled += (_, _) => SetHover(false);
        // The event follows the effective value (a disabled parent too) but comes after the change; the callback comes
        // with it, so a capture or a render right after a binding sets IsEnabled sees the right colours.
        IsEnabledChanged += (_, _) => Restyle();
        RegisterPropertyChangedCallback(IsEnabledProperty, (_, _) => Restyle());
        Restyle();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public ButtonKind Kind
    {
        get => (ButtonKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    private void Refresh()
    {
        _label.Text = Text;
        _label.Visibility = Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _glyph.Icon = Icon;
        _glyph.Visibility = Icon.Length > 0 && !IsBusy ? Visibility.Visible : Visibility.Collapsed;
        _ring.IsActive = IsBusy;
        _ring.Visibility = IsBusy ? Visibility.Visible : Visibility.Collapsed;
        // A text set while the button shows (Add machine's "Set up" after the check) came out blank: the row measures
        // again whenever what it holds changes.
        _row.InvalidateMeasure();
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, Text.Length > 0 ? Text : ToolTipText());
    }

    private string ToolTipText()
    {
        return ToolTipService.GetToolTip(this) as string ?? "";
    }

    private void SetHover(bool hovered)
    {
        _hovered = hovered;
        Restyle();
    }

    private void Restyle()
    {
        var (fill, hoverFill, foreground, hoverForeground, stroke) = Kind switch
        {
            ButtonKind.Accent => ("AccentFillBrush", "AccentFillHoverBrush", "TextOnAccentBrush", "TextOnAccentBrush",
                null),
            ButtonKind.Danger => ("CriticalBrush", "CriticalBrush", "TextOnAccentBrush", "TextOnAccentBrush", null),
            ButtonKind.Standard => ("ControlFillBrush", "ControlFillHoverBrush", "TextPrimaryBrush", "TextPrimaryBrush",
                "ControlStrokeBrush"),
            ButtonKind.Icon => (null, "SubtleFillHoverBrush", "TextSecondaryBrush", "TextPrimaryBrush", null),
            ButtonKind.IconAccent => ("AccentFillBrush", "AccentFillHoverBrush", "TextOnAccentBrush",
                "TextOnAccentBrush", null),
            _ => ((string?)null, "SubtleFillHoverBrush", "AccentTextBrush", "AccentTextBrush", (string?)null)
        };

        if (!IsEnabled)
            (fill, foreground, hoverForeground) = (fill is null ? null : "ControlFillBrush", "TextDisabledBrush",
                "TextDisabledBrush");

        Background = ThemeResources.Brush((_hovered && IsEnabled ? hoverFill : fill) ?? "HitFillBrush");
        BorderThickness = new Thickness(stroke is null ? 0 : 1);
        BorderBrush = stroke is null ? null : ThemeResources.Brush(stroke);
        var text = ThemeResources.Brush(_hovered && IsEnabled ? hoverForeground : foreground);
        _label.Foreground = text;
        _glyph.Stroke = text;
        _ring.Foreground = text;

        var isIcon = Kind is ButtonKind.Icon or ButtonKind.IconAccent;
        var isText = Kind == ButtonKind.Text;
        _label.FontSize = isText ? 12 : 14;
        Height = isIcon || isText ? 28 : 32;
        Width = isIcon ? 28 : double.NaN;
        Padding = isIcon ? new Thickness(0) : isText ? new Thickness(8, 0, 8, 0) : new Thickness(12, 0, 12, 0);
        Refresh();
    }
}
