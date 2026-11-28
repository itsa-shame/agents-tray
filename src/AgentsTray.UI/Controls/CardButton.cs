using System.Windows.Input;

namespace AgentsTray.UI.Controls;

public enum ButtonKind
{
    /// <summary>Accent fill, text on accent: the primary action.</summary>
    Accent,

    /// <summary>Control fill with a hairline stroke.</summary>
    Standard,

    /// <summary>A 28 px icon button, subtle fill on hover.</summary>
    Icon,

    /// <summary>A 28 px icon button in accent fill: one that is on ("find by shortcut" waiting for keys).</summary>
    IconAccent,

    /// <summary>Accent text, subtle fill on hover.</summary>
    Text,

    /// <summary>Critical fill: confirms something destructive.</summary>
    Danger,
}

/// <summary>
/// The card's button, drawn the same on every platform: a rounded border with an optional glyph and
/// text, colours from the theme tokens, a hover fill. A button held narrower than its text (a
/// MaximumWidthRequest) cuts the text with "…". Taps run <see cref="Command"/>; a disabled
/// button is greyed out and ignores the pointer. Every colour is a resource, the "no fill" ones
/// included (HitFill: invisible, yet the whole box takes the pointer), because a value set from
/// code would outrank the hover fill's resource.
/// </summary>
public sealed class CardButton : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(CardButton), "", propertyChanged: (b, _, _) => ((CardButton)b).Refresh());

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(CardButton), "", propertyChanged: (b, _, _) => ((CardButton)b).Refresh());

    /// <summary>The icon's box; 12 (the icons' grid) unless a button needs a bigger one, such as the card's gear.</summary>
    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
        nameof(IconSize), typeof(double), typeof(CardButton), Glyph.DesignSize, propertyChanged: (b, _, value) => ((CardButton)b)._glyph.Size = (double)value);

    public static readonly BindableProperty KindProperty = BindableProperty.Create(
        nameof(Kind), typeof(ButtonKind), typeof(CardButton), ButtonKind.Standard, propertyChanged: (b, _, _) => ((CardButton)b).Restyle());

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(CardButton));

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(CardButton));

    private readonly Border _chrome = new() { StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 } };
    private readonly Glyph _glyph = new();
    private readonly Label _label = new() { VerticalTextAlignment = TextAlignment.Center, MaxLines = 1, LineBreakMode = LineBreakMode.TailTruncation };
    // The text gives way when the button is held narrower than it (MaximumWidthRequest, a tight cell): it ends in "…".
    private readonly ShrinkRow _content = new() { Spacing = 8, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private bool _hovered;

    public CardButton()
    {
        _content.Add(_glyph);
        _content.Add(_label);
        ShrinkRow.SetShrinks(_label, true);
        _chrome.Content = _content;
        Content = _chrome;
        _label.SetDynamicResource(Label.FontFamilyProperty, "FontText");
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => SetHover(true);
        pointer.PointerExited += (_, _) => SetHover(false);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (IsEnabled && Command?.CanExecute(CommandParameter) == true)
            {
                Command.Execute(CommandParameter);
            }
        };
        _chrome.GestureRecognizers.Add(pointer);
        _chrome.GestureRecognizers.Add(tap);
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

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsEnabled))
        {
            Restyle();
        }
    }

    private void Refresh()
    {
        _label.Text = Text;
        _label.IsVisible = Text.Length > 0;
        _glyph.Icon = Icon;
        _glyph.IsVisible = Icon.Length > 0;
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
            ButtonKind.Accent => ("AccentFillBrush", "AccentFillHoverBrush", "TextOnAccentColor", "TextOnAccentColor", null),
            ButtonKind.Danger => ("CriticalBrush", "CriticalBrush", "TextOnAccentColor", "TextOnAccentColor", null),
            ButtonKind.Standard => ("ControlFillBrush", "ControlFillHoverBrush", "TextPrimaryColor", "TextPrimaryColor", "ControlStrokeBrush"),
            ButtonKind.Icon => ((string?)null, "SubtleFillHoverBrush", "TextSecondaryColor", "TextPrimaryColor", null),
            ButtonKind.IconAccent => ("AccentFillBrush", "AccentFillHoverBrush", "TextOnAccentColor", "TextOnAccentColor", null),
            _ => (null, "SubtleFillHoverBrush", "AccentTextColor", "AccentTextColor", (string?)null),
        };

        if (!IsEnabled)
        {
            (fill, foreground, hoverForeground) = (fill is null ? null : "ControlFillBrush", "TextDisabledColor", "TextDisabledColor");
        }

        var background = (_hovered && IsEnabled ? hoverFill : fill) ?? "HitFillBrush";
        _chrome.SetDynamicResource(Border.BackgroundProperty, background);

        _chrome.StrokeThickness = stroke is null ? 0 : 1;
        if (stroke is not null)
        {
            _chrome.SetDynamicResource(Border.StrokeProperty, stroke);
        }

        var text = _hovered && IsEnabled ? hoverForeground : foreground;
        _label.SetDynamicResource(Label.TextColorProperty, text);
        _glyph.SetDynamicResource(Glyph.StrokeProperty, text.Replace("Color", "Brush", StringComparison.Ordinal));

        var isIcon = Kind is ButtonKind.Icon or ButtonKind.IconAccent;
        var isText = Kind == ButtonKind.Text;
        _label.FontSize = isText ? 12 : 14;
        _chrome.HeightRequest = isIcon || isText ? 28 : 32;
        _chrome.WidthRequest = isIcon ? 28 : -1;
        _chrome.Padding = isIcon ? new Thickness(0) : isText ? new Thickness(8, 0) : new Thickness(12, 0);
        Refresh();
    }
}
