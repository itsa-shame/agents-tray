using AgentsToolkit.UI.Design;
using Microsoft.Maui.Controls.Shapes;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     A check box's mark drawn like WinUI's: a rounded square, filled with the accent and holding a check
///     when checked. Colours come from resources only (a value set from code would outrank them).
/// </summary>
public sealed class CheckMark : ContentView
{
    private const double BoxSize = 18;
    private const double Corner = 4;

    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(CheckMark), false,
        propertyChanged: (b, _, _) => ((CheckMark)b).Restyle());

    private readonly Border _box = new()
    {
        WidthRequest = BoxSize,
        HeightRequest = BoxSize,
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = Corner }
    };

    private readonly Glyph _check = new() { Icon = Icons.Check };

    public CheckMark()
    {
        WidthRequest = BoxSize;
        HeightRequest = BoxSize;
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
        _check.SetDynamicResource(Glyph.StrokeProperty, "TextOnAccentBrush");
        Content = new Grid { Children = { _box, _check } };
        Restyle();
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    private void Restyle()
    {
        _box.SetDynamicResource(BackgroundProperty, IsChecked ? "AccentFillBrush" : "ControlFillBrush");
        _box.SetDynamicResource(Border.StrokeProperty, IsChecked ? "AccentFillBrush" : "TextSecondaryBrush");
        _check.IsVisible = IsChecked;
    }
}