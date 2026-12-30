namespace AgentsToolkit.UI.Common.Controls;

/// <summary>A 4 px progress bar: track plus fill, radius 2 (native progress bars differ too much per platform).</summary>
public sealed class Meter : Grid
{
    public static readonly BindableProperty PercentProperty = BindableProperty.Create(
        nameof(Percent), typeof(double), typeof(Meter), 0.0, propertyChanged: (b, _, _) => ((Meter)b).Layout());

    public static readonly BindableProperty FillProperty = BindableProperty.Create(
        nameof(Fill), typeof(Color), typeof(Meter), Colors.Transparent,
        propertyChanged: (b, _, value) => ((Meter)b)._fill.Color = (Color)value);

    private readonly BoxView _fill = new() { CornerRadius = 2 };

    private readonly BoxView _track = new() { CornerRadius = 2 };

    public Meter()
    {
        HeightRequest = 4;
        VerticalOptions = LayoutOptions.Center;
        _track.SetDynamicResource(BoxView.ColorProperty, "TrackFillColor");
        SetDynamicResource(FillProperty, "AccentFillColor");
        Add(_track);
        Add(_fill);
        SetColumnSpan((IView)_track, 2);
        Layout();
    }

    public double Percent
    {
        get => (double)GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public Color Fill
    {
        get => (Color)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    private void Layout()
    {
        var percent = Math.Clamp(Percent, 0, 100);
        ColumnDefinitions =
        [
            new ColumnDefinition(new GridLength(percent, GridUnitType.Star)),
            new ColumnDefinition(new GridLength(100 - percent, GridUnitType.Star))
        ];
        _fill.IsVisible = percent > 0;
    }
}