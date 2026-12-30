using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     An agent's mark inside two limit rings, filled clockwise from the top: the outer one is the 5-hour window, the
///     inner one the weekly window (accent, caution from 80 %, critical from 95 %). Tracks and fills are paths from
///     <see cref="RingArc" />. <see cref="Box" /> sizes the square; the rings keep their stroke and the mark scales with
///     the box. <see cref="Tint" /> fills a disc up to the outer ring, behind the inner ring and the mark (the tile's
///     colour, config <c>tiles</c>).
/// </summary>
public sealed partial class LimitRings : Grid
{
    public const double DefaultBox = 56;
    private const double MarkShare = 26.0 / DefaultBox;

    /// <summary>Below this box the rings get thinner, so the mark keeps room inside them.</summary>
    private const double SmallBox = 40;

    public static readonly DependencyProperty BoxProperty = DependencyProperty.Register(
        nameof(Box), typeof(double), typeof(LimitRings),
        new PropertyMetadata(DefaultBox, (d, _) => ((LimitRings)d).Resize()));

    public static readonly DependencyProperty AgentProperty = DependencyProperty.Register(
        nameof(Agent), typeof(AgentKind), typeof(LimitRings),
        new PropertyMetadata(AgentKind.Claude, (d, e) => ((LimitRings)d)._mark.Agent = (AgentKind)e.NewValue));

    public static readonly DependencyProperty OuterProperty = DependencyProperty.Register(
        nameof(Outer), typeof(LimitRow), typeof(LimitRings),
        new PropertyMetadata(null, (d, _) => ((LimitRings)d).FillRings()));

    public static readonly DependencyProperty InnerProperty = DependencyProperty.Register(
        nameof(Inner), typeof(LimitRow), typeof(LimitRings),
        new PropertyMetadata(null, (d, _) => ((LimitRings)d).FillRings()));

    public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
        nameof(Tint), typeof(TileColor), typeof(LimitRings),
        new PropertyMetadata(TileColor.None,
            (d, e) => ((LimitRings)d)._disc.Fill = ThemeResources.Brush(ThemeResources.TileTintKey((TileColor)e.NewValue))));

    private readonly Ellipse _disc = new()
        { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    private readonly Path _inner = Ring(false);
    private readonly Path _innerTrack = Ring(true);

    private readonly AgentMarkView _mark = new()
        { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    private readonly Path _outer = Ring(false);
    private readonly Path _outerTrack = Ring(true);

    public LimitRings()
    {
        IsHitTestVisible = false;
        _outerTrack.Stroke = _innerTrack.Stroke = ThemeResources.Brush("TrackFillBrush");
        _disc.Fill = ThemeResources.Brush(ThemeResources.TileTintKey(TileColor.None));
        foreach (var child in new UIElement[] { _disc, _outerTrack, _outer, _innerTrack, _inner, _mark })
            Children.Add(child);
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

    private static Path Ring(bool flat)
    {
        var cap = flat ? PenLineCap.Flat : PenLineCap.Round;
        return new Path { Stretch = Stretch.None, StrokeStartLineCap = cap, StrokeEndLineCap = cap };
    }

    /// <summary>Sizes the square and its paths, draws the tracks and fills the rings again.</summary>
    private void Resize()
    {
        Width = Height = Box;
        foreach (var ring in new[] { _outerTrack, _outer, _innerTrack, _inner })
        {
            ring.Width = ring.Height = Box;
            ring.StrokeThickness = Stroke;
        }

        _outerTrack.Data = Icons.Parse(RingArc.PathData(Center, OuterRadius, 1));
        _innerTrack.Data = Icons.Parse(RingArc.PathData(Center, InnerRadius, 1));
        _mark.Size = Math.Round(Box * MarkShare);
        _disc.Width = _disc.Height = DiscDiameter;
        FillRings();
    }

    private void FillRings()
    {
        Fill(_outer, OuterRadius, Outer);
        Fill(_inner, InnerRadius, Inner);
    }

    /// <summary>The used share of the window; nothing drawn without data.</summary>
    private void Fill(Path ring, double radius, LimitRow? limit)
    {
        var data = limit is null ? "" : RingArc.PathData(Center, radius, limit.Percent / 100);
        ring.Data = data.Length == 0 ? null : Icons.Parse(data);
        ring.Stroke = ThemeResources.Brush(limit?.Level switch
        {
            LimitLevel.Critical => "CriticalBrush",
            LimitLevel.Caution => "CautionBrush",
            _ => "AccentFillBrush"
        });
    }
}
