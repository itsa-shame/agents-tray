using Microsoft.Maui.Controls.Shapes;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     A radio button's mark drawn like WinUI's: a ring, filled with the accent and holding a dot when
///     checked. Colours come from resources only (a value set from code would outrank them).
/// </summary>
public sealed class RadioMark : ContentView
{
    private const double RingSize = 18;
    private const double DotSize = 8;

    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(RadioMark), false,
        propertyChanged: (b, _, _) => ((RadioMark)b).Restyle());

    private readonly Ellipse _dot = new()
    {
        WidthRequest = DotSize, HeightRequest = DotSize, HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    private readonly Ellipse _ring = new() { WidthRequest = RingSize, HeightRequest = RingSize, StrokeThickness = 1 };

    public RadioMark()
    {
        WidthRequest = RingSize;
        HeightRequest = RingSize;
        VerticalOptions = LayoutOptions.Center;
        InputTransparent = true;
        _dot.SetDynamicResource(Shape.FillProperty, "TextOnAccentBrush");
        Content = new Grid { Children = { _ring, _dot } };
        Restyle();
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    private void Restyle()
    {
        _ring.SetDynamicResource(Shape.FillProperty, IsChecked ? "AccentFillBrush" : "ControlFillBrush");
        _ring.SetDynamicResource(Shape.StrokeProperty, IsChecked ? "AccentFillBrush" : "TextSecondaryBrush");
        _dot.IsVisible = IsChecked;
    }
}