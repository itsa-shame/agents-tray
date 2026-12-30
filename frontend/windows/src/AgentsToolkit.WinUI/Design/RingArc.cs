using System.Globalization;

namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The filled part of a limit ring: an arc clockwise from the top of a circle, as absolute path data
///     (its arcs already turned into cubic curves by <see cref="SvgPathData.Simplify" />).
/// </summary>
public static class RingArc
{
    /// <param name="center">The circle's centre on both axes (the ring sits in a square).</param>
    /// <param name="fraction">The share used, 0 to 1; nothing below or at 0, the whole circle from 1.</param>
    public static string PathData(double center, double radius, double fraction)
    {
        if (!(fraction > 0)) return "";

        var r = Number(radius);
        var top = Point(center, center - radius);
        if (fraction >= 1)
        {
            var bottom = Point(center, center + radius);
            return SvgPathData.Simplify($"M {top} A {r} {r} 0 0 1 {bottom} A {r} {r} 0 0 1 {top}");
        }

        var angle = -Math.PI / 2 + 2 * Math.PI * fraction;
        var end = Point(center + radius * Math.Cos(angle), center + radius * Math.Sin(angle));
        var largeArc = fraction > 0.5 ? 1 : 0;
        return SvgPathData.Simplify($"M {top} A {r} {r} 0 {largeArc} 1 {end}");
    }

    private static string Point(double x, double y)
    {
        return Number(x) + " " + Number(y);
    }

    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}