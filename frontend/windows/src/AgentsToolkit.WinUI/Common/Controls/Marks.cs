using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>A 16 px radio mark: a hairline circle, filled in the accent with a dot when checked.</summary>
public sealed partial class RadioMark : Grid
{
    private const double MarkSize = 16;
    private const double DotSize = 6;

    private readonly Ellipse _dot = new() { Width = DotSize, Height = DotSize };
    private readonly Ellipse _ring = new() { Width = MarkSize, Height = MarkSize, StrokeThickness = 1 };
    private bool _isChecked;

    public RadioMark()
    {
        Width = Height = MarkSize;
        IsHitTestVisible = false;
        VerticalAlignment = VerticalAlignment.Center;
        Children.Add(_ring);
        Children.Add(_dot);
        Restyle();
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            _isChecked = value;
            Restyle();
        }
    }

    private void Restyle()
    {
        _ring.Fill = ThemeResources.Brush(_isChecked ? "AccentFillBrush" : "ControlFillBrush");
        _ring.Stroke = ThemeResources.Brush(_isChecked ? "AccentFillBrush" : "TextSecondaryBrush");
        _dot.Fill = ThemeResources.Brush("TextOnAccentBrush");
        _dot.Visibility = _isChecked ? Visibility.Visible : Visibility.Collapsed;
    }
}

/// <summary>A 16 px check box mark: a hairline rounded square, filled in the accent with a tick when checked.</summary>
public sealed partial class CheckMark : Grid
{
    private const double MarkSize = 16;

    private readonly Border _box = new()
    {
        Width = MarkSize, Height = MarkSize, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1)
    };

    private readonly Glyph _tick = new() { Icon = Icons.Check };
    private bool _isChecked;

    public CheckMark()
    {
        Width = Height = MarkSize;
        IsHitTestVisible = false;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
        Children.Add(_box);
        Children.Add(_tick);
        Restyle();
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            _isChecked = value;
            Restyle();
        }
    }

    private void Restyle()
    {
        _box.Background = ThemeResources.Brush(_isChecked ? "AccentFillBrush" : "ControlFillBrush");
        _box.BorderBrush = ThemeResources.Brush(_isChecked ? "AccentFillBrush" : "TextSecondaryBrush");
        _tick.Stroke = ThemeResources.Brush("TextOnAccentBrush");
        _tick.Visibility = _isChecked ? Visibility.Visible : Visibility.Collapsed;
    }
}
