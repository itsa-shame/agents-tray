using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>A 4 px progress bar: track plus fill, radius 2.</summary>
public sealed partial class Meter : Grid
{
    public static readonly DependencyProperty PercentProperty = DependencyProperty.Register(
        nameof(Percent), typeof(double), typeof(Meter), new PropertyMetadata(0.0, (d, _) => ((Meter)d).Layout()));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(Meter),
        new PropertyMetadata(null, (d, e) => ((Meter)d)._fill.Background = e.NewValue as Brush));

    private readonly Border _fill = new() { CornerRadius = new CornerRadius(2) };

    public Meter()
    {
        Height = 4;
        VerticalAlignment = VerticalAlignment.Center;
        var track = new Border
            { CornerRadius = new CornerRadius(2), Background = ThemeResources.Brush("TrackFillBrush") };
        _fill.Background = ThemeResources.Brush("AccentFillBrush");
        SetColumnSpan(track, 2);
        Children.Add(track);
        Children.Add(_fill);
        Layout();
    }

    public double Percent
    {
        get => (double)GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    private void Layout()
    {
        var percent = Math.Clamp(Percent, 0, 100);
        ColumnDefinitions.Clear();
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(percent, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100 - percent, GridUnitType.Star) });
        _fill.Visibility = percent > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
