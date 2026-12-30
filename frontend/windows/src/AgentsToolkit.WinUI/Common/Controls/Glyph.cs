using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A stroke icon drawn on the 12 px grid of <see cref="Icons" />: set <see cref="Icon" />. <see cref="Size" /> other
///     than 12 stretches the drawing to fill that box (the stroke keeps its width).
/// </summary>
public sealed partial class Glyph : Grid
{
    /// <summary>The grid the icons are drawn on.</summary>
    public const double DesignSize = 12;

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(Glyph),
        new PropertyMetadata("", (d, _) => ((Glyph)d).Redraw()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(Glyph),
        new PropertyMetadata(DesignSize, (d, _) => ((Glyph)d).Resize()));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Glyph),
        new PropertyMetadata(null, (d, e) => ((Glyph)d)._path.Stroke = e.NewValue as Brush));

    private readonly Path _path = new()
    {
        Width = DesignSize,
        Height = DesignSize,
        Stretch = Stretch.None,
        StrokeThickness = 1.2,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round
    };

    public Glyph()
    {
        Width = Height = DesignSize;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Center;
        IsHitTestVisible = false;
        _path.Stroke = ThemeResources.Brush("TextSecondaryBrush");
        Children.Add(_path);
    }

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    private void Resize()
    {
        Width = Height = _path.Width = _path.Height = Size;
        _path.Stretch = Size == DesignSize ? Stretch.None : Stretch.Uniform;
    }

    private void Redraw()
    {
        _path.Data = string.IsNullOrEmpty(Icon) ? null : Icons.Parse(Icon);
    }
}
