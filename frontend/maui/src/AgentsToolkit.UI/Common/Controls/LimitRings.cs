using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.UI.Components.Card.Models;
using AgentsToolkit.UI.Design;
using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>
///     An agent's mark inside two limit rings, filled clockwise from the top: the outer one is the 5-hour
///     window, the inner one the weekly window (accent, caution from 80 %, critical from 95 %). Tracks and
///     fills are paths from <see cref="RingArc" />: cubic curves only, the same pixels on every platform.
///     <see cref="Box" /> sizes the square (56 on a regular tile, smaller on a compact one); the rings keep
///     their stroke and the mark scales with the box. <see cref="Tint" /> fills a disc up to the outer ring, behind the
///     inner
///     ring and the mark (the tile's colour, config <c>tiles</c>).
/// </summary>
public sealed class LimitRings : ContentView
{
    public const double DefaultBox = 56;
    private const double MarkShare = 26.0 / DefaultBox;

    /// <summary>Below this box the rings get thinner, so the mark keeps room inside them.</summary>
    private const double SmallBox = 40;

    public static readonly BindableProperty BoxProperty = BindableProperty.Create(
        nameof(Box), typeof(double), typeof(LimitRings), DefaultBox,
        propertyChanged: (b, _, _) => ((LimitRings)b).Resize());

    public static readonly BindableProperty AgentProperty = BindableProperty.Create(
        nameof(Agent), typeof(AgentKind), typeof(LimitRings), AgentKind.Claude,
        propertyChanged: (b, _, value) => ((LimitRings)b)._mark.Agent = (AgentKind)value);

    public static readonly BindableProperty OuterProperty = BindableProperty.Create(
        nameof(Outer), typeof(LimitRow), typeof(LimitRings), propertyChanged: (b, _, _) => ((LimitRings)b).FillRings());

    public static readonly BindableProperty InnerProperty = BindableProperty.Create(
        nameof(Inner), typeof(LimitRow), typeof(LimitRings), propertyChanged: (b, _, _) => ((LimitRings)b).FillRings());

    public static readonly BindableProperty TintProperty = BindableProperty.Create(
        nameof(Tint), typeof(TileColor), typeof(LimitRings), TileColor.None,
        propertyChanged: (b, _, value) =>
            ((LimitRings)b)._disc.SetDynamicResource(Shape.FillProperty, ThemeResources.TileTintKey((TileColor)value)));

    private readonly Ellipse _disc = new()
        { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, StrokeThickness = 0 };

    private readonly ShapePath _inner = Ring(false);
    private readonly ShapePath _innerTrack = Ring(true);

    private readonly AgentMarkView _mark = new()
        { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

    private readonly ShapePath _outer = Ring(false);

    private readonly ShapePath _outerTrack = Ring(true);

    public LimitRings()
    {
        InputTransparent = true;
        _outerTrack.SetDynamicResource(Shape.StrokeProperty, "TrackFillBrush");
        _innerTrack.SetDynamicResource(Shape.StrokeProperty, "TrackFillBrush");
        _disc.SetDynamicResource(Shape.FillProperty, ThemeResources.TileTintKey(TileColor.None));
        Content = new Grid { Children = { _disc, _outerTrack, _outer, _innerTrack, _inner, _mark } };
        Resize();
    }

    /// <summary>The side of the square the rings are drawn in.</summary>
    public double Box
    {
        get => (double)GetValue(BoxProperty);
        set => SetValue(BoxProperty, value);
    }

    public AgentKind Agent
    {
        get => (AgentKind)GetValue(AgentProperty);
        set => SetValue(AgentProperty, value);
    }

    public LimitRow? Outer
    {
        get => (LimitRow?)GetValue(OuterProperty);
        set => SetValue(OuterProperty, value);
    }

    public LimitRow? Inner
    {
        get => (LimitRow?)GetValue(InnerProperty);
        set => SetValue(InnerProperty, value);
    }

    /// <summary>The disc behind the mark; none leaves it transparent.</summary>
    public TileColor Tint
    {
        get => (TileColor)GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    private double Center => Box / 2;

    private double Stroke => Box < SmallBox ? 2 : 3;

    private double RingGap => Box < SmallBox ? 1 : 2;

    private double OuterRadius => (Box - Stroke) / 2;

    private double InnerRadius => OuterRadius - Stroke - RingGap;

    /// <summary>Everything inside the outer ring's stroke: the inner ring lies on the disc.</summary>
    private double DiscDiameter => 2 * (OuterRadius - Stroke / 2);

    private static ShapePath Ring(bool flat)
    {
        return new ShapePath
        {
            Aspect = Stretch.None,
            StrokeLineCap = flat ? PenLineCap.Flat : PenLineCap.Round,
            Fill = Brush.Transparent
        };
    }

    /// <summary>Sizes the square and its paths, draws the tracks and fills the rings again.</summary>
    private void Resize()
    {
        WidthRequest = HeightRequest = Box;
        foreach (var ring in new[] { _outerTrack, _outer, _innerTrack, _inner })
        {
            ring.WidthRequest = ring.HeightRequest = Box;
            ring.StrokeThickness = Stroke;
        }

        _outerTrack.Data = Icons.Parse(RingArc.PathData(Center, OuterRadius, 1));
        _innerTrack.Data = Icons.Parse(RingArc.PathData(Center, InnerRadius, 1));
        _mark.Size = Math.Round(Box * MarkShare);
        _disc.WidthRequest = _disc.HeightRequest = DiscDiameter;
        FillRings();
    }

    private void FillRings()
    {
        Fill(_outer, OuterRadius, Outer);
        Fill(_inner, InnerRadius, Inner);
    }

    /// <summary>The used share of the window; nothing drawn without data.</summary>
    private void Fill(ShapePath ring, double radius, LimitRow? limit)
    {
        var data = limit is null ? "" : RingArc.PathData(Center, radius, limit.Percent / 100);
        ring.Data = data.Length == 0 ? null : Icons.Parse(data);
        ring.SetDynamicResource(Shape.StrokeProperty, limit?.Level switch
        {
            LimitLevel.Critical => "CriticalBrush",
            LimitLevel.Caution => "CautionBrush",
            _ => "AccentFillBrush"
        });
    }
}