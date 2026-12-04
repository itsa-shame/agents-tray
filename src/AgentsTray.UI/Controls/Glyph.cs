using AgentsTray.UI.Design;
using Microsoft.Maui.Controls.Shapes;

using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace AgentsTray.UI.Controls;

/// <summary>
///     A stroke icon drawn on the 12 px grid of <see cref="Icons" />: set <see cref="Icon" />; each glyph gets its own
///     geometry. <see cref="Size" /> other than 12 stretches the drawing to fill that box (the stroke keeps its width).
/// </summary>
public sealed class Glyph : ContentView
{
    /// <summary>The grid the icons are drawn on.</summary>
    public const double DesignSize = 12;

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Glyph), DesignSize,
        propertyChanged: (b, _, value) => ((Glyph)b).Resize((double)value));

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(Glyph), "", propertyChanged: (b, _, _) => ((Glyph)b).Redraw());

    public static readonly BindableProperty StrokeProperty = BindableProperty.Create(
        nameof(Stroke), typeof(Brush), typeof(Glyph), Brush.Transparent,
        propertyChanged: (b, _, value) => ((Glyph)b)._path.Stroke = (Brush)value);

    private readonly ShapePath _path = new()
    {
        WidthRequest = 12,
        HeightRequest = 12,
        Aspect = Stretch.None,
        StrokeThickness = 1.2,
        StrokeLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        Fill = Brush.Transparent
    };

    public Glyph()
    {
        WidthRequest = 12;
        HeightRequest = 12;
        VerticalOptions = LayoutOptions.Center;
        HorizontalOptions = LayoutOptions.Center;
        InputTransparent = true;
        Content = _path;
        SetDynamicResource(StrokeProperty, "TextSecondaryBrush");
    }

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    private void Resize(double size)
    {
        WidthRequest = size;
        HeightRequest = size;
        _path.WidthRequest = size;
        _path.HeightRequest = size;
        _path.Aspect = size == DesignSize ? Stretch.None : Icons.FillAspect;
        Redraw();
    }

    /// <summary>The icon at the grid's size as drawn; at another size fitted to it (<see cref="Icons.Fitted" />).</summary>
    private void Redraw()
    {
        var icon = Icon;
        _path.Data = string.IsNullOrEmpty(icon) ? null :
            Size == DesignSize ? Icons.Parse(icon) : Icons.Fitted(icon, Size);
    }
}

/// <summary>The robot mark in the card header.</summary>
public sealed class MarkView : ContentView
{
    public MarkView()
    {
        var mark = new ShapePath
            { Data = Icons.Mark(16), Aspect = Icons.FillAspect, WidthRequest = 16, HeightRequest = 16 };
        mark.SetDynamicResource(Shape.FillProperty, "AccentTextBrush");
        WidthRequest = 16;
        HeightRequest = 16;
        InputTransparent = true;
        Content = mark;
    }
}