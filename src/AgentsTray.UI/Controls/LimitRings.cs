using AgentsTray.Core.Agents;
using AgentsTray.Core.Design;
using AgentsTray.Core.Presentation;
using AgentsTray.UI.Design;
using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace AgentsTray.UI.Controls;

/// <summary>
/// An agent's mark inside two limit rings, filled clockwise from the top: the outer one is the 5-hour
/// window, the inner one the weekly window (accent, caution from 80 %, critical from 95 %). Tracks and
/// fills are paths from <see cref="RingArc"/>: cubic curves only, the same pixels on every platform.
/// </summary>
public sealed class LimitRings : ContentView
{
    public const double Box = 56;
    private const double Stroke = 3;
    private const double OuterRadius = (Box - Stroke) / 2;
    private const double InnerRadius = OuterRadius - Stroke - 2;
    private const double MarkSize = 26;
    private const double Center = Box / 2;

    public static readonly BindableProperty AgentProperty = BindableProperty.Create(
        nameof(Agent), typeof(AgentKind), typeof(LimitRings), AgentKind.Claude, propertyChanged: (b, _, value) => ((LimitRings)b)._mark.Agent = (AgentKind)value);

    public static readonly BindableProperty OuterProperty = BindableProperty.Create(
        nameof(Outer), typeof(LimitRow), typeof(LimitRings), propertyChanged: (b, _, value) => Fill(((LimitRings)b)._outer, OuterRadius, value as LimitRow));

    public static readonly BindableProperty InnerProperty = BindableProperty.Create(
        nameof(Inner), typeof(LimitRow), typeof(LimitRings), propertyChanged: (b, _, value) => Fill(((LimitRings)b)._inner, InnerRadius, value as LimitRow));

    private readonly ShapePath _outer = Ring();
    private readonly ShapePath _inner = Ring();
    private readonly AgentMarkView _mark = new() { Size = MarkSize, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

    public LimitRings()
    {
        WidthRequest = HeightRequest = Box;
        InputTransparent = true;
        Content = new Grid { Children = { Track(OuterRadius), _outer, Track(InnerRadius), _inner, _mark } };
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

    private static ShapePath Ring() => new()
    {
        WidthRequest = Box,
        HeightRequest = Box,
        Aspect = Stretch.None,
        StrokeThickness = Stroke,
        StrokeLineCap = PenLineCap.Round,
        Fill = Brush.Transparent,
    };

    private static ShapePath Track(double radius)
    {
        var track = Ring();
        track.StrokeLineCap = PenLineCap.Flat;
        track.Data = Icons.Parse(RingArc.PathData(Center, radius, 1));
        track.SetDynamicResource(Shape.StrokeProperty, "TrackFillBrush");
        return track;
    }

    /// <summary>The used share of the window; nothing drawn without data.</summary>
    private static void Fill(ShapePath ring, double radius, LimitRow? limit)
    {
        var data = limit is null ? "" : RingArc.PathData(Center, radius, limit.Percent / 100);
        ring.Data = data.Length == 0 ? null : Icons.Parse(data);
        ring.SetDynamicResource(Shape.StrokeProperty, limit?.Level switch
        {
            LimitLevel.Critical => "CriticalBrush",
            LimitLevel.Caution => "CautionBrush",
            _ => "AccentFillBrush",
        });
    }
}
