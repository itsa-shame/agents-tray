namespace AgentsTray.Core.Design;

/// <summary>
/// The app's mark: a robot head with big antennas on a 16×16 grid (head minus eye holes, antenna
/// stems with balls). The tray icon rasterizes it; the card draws <see cref="PathData"/>.
/// </summary>
public static class RobotMark
{
    public const double DesignSize = 16;

    public static readonly (double Left, double Top, double Right, double Bottom, double Radius) Head = (1.5, 7, 14.5, 14.5, 2.5);

    public static readonly (double X, double Y, double R)[] Eyes = [(5.5, 10.75, 1.6), (10.5, 10.75, 1.6)];

    public static readonly (double X, double Y, double R)[] Balls = [(2.8, 2.4, 1.9), (13.2, 2.4, 1.9)];

    /// <summary>Antenna stems from inside the head to the balls, 1.5 wide, as clockwise quads.</summary>
    public static readonly (double X, double Y)[][] Stems =
    [
        [(4.52, 7.816), (2.52, 3.516), (3.88, 2.884), (5.88, 7.184)],
        [(10.12, 7.184), (12.12, 2.884), (13.48, 3.516), (11.48, 7.816)],
    ];

    /// <summary>
    /// Path markup for XAML (F1 = non-zero fill): the head and antennas run clockwise and the eyes
    /// counter-clockwise, so the eyes become holes while overlapping parts stay filled.
    /// </summary>
    public const string PathData =
        "F1 M4,7 H12 A2.5,2.5 0 0 1 14.5,9.5 V12 A2.5,2.5 0 0 1 12,14.5 H4 A2.5,2.5 0 0 1 1.5,12 V9.5 A2.5,2.5 0 0 1 4,7 Z " +
        "M3.9,10.75 A1.6,1.6 0 0 0 7.1,10.75 A1.6,1.6 0 0 0 3.9,10.75 Z " +
        "M8.9,10.75 A1.6,1.6 0 0 0 12.1,10.75 A1.6,1.6 0 0 0 8.9,10.75 Z " +
        "M4.52,7.816 L2.52,3.516 L3.88,2.884 L5.88,7.184 Z " +
        "M10.12,7.184 L12.12,2.884 L13.48,3.516 L11.48,7.816 Z " +
        "M0.9,2.4 A1.9,1.9 0 0 1 4.7,2.4 A1.9,1.9 0 0 1 0.9,2.4 Z " +
        "M11.3,2.4 A1.9,1.9 0 0 1 15.1,2.4 A1.9,1.9 0 0 1 11.3,2.4 Z";

    /// <summary>Whether a point of the 16×16 design grid is inked.</summary>
    public static bool Contains(double x, double y)
    {
        if (Balls.Any(ball => Geometry.InCircle(x, y, ball.X, ball.Y, ball.R)) || Stems.Any(stem => Geometry.InConvexPolygon(x, y, stem)))
        {
            return true;
        }

        return Geometry.InRoundedRect(x, y, Head.Left, Head.Top, Head.Right, Head.Bottom, Head.Radius)
            && !Eyes.Any(eye => Geometry.InCircle(x, y, eye.X, eye.Y, eye.R));
    }
}

internal static class Geometry
{
    public static bool InCircle(double x, double y, double cx, double cy, double r) => Square(x - cx) + Square(y - cy) <= r * r;

    public static bool InRoundedRect(double x, double y, double left, double top, double right, double bottom, double r)
    {
        if (x < left || x > right || y < top || y > bottom)
        {
            return false;
        }

        var cx = Math.Clamp(x, left + r, right - r);
        var cy = Math.Clamp(y, top + r, bottom - r);
        return InCircle(x, y, cx, cy, r);
    }

    /// <summary>Inside a clockwise (screen coordinates) convex polygon: on the right of every edge.</summary>
    public static bool InConvexPolygon(double x, double y, IReadOnlyList<(double X, double Y)> points)
    {
        for (var i = 0; i < points.Count; i++)
        {
            var (ax, ay) = points[i];
            var (bx, by) = points[(i + 1) % points.Count];
            if ((bx - ax) * (y - ay) - (by - ay) * (x - ax) < 0)
            {
                return false;
            }
        }

        return true;
    }

    public static double DistanceToSegment(double x, double y, double ax, double ay, double bx, double by)
    {
        var dx = bx - ax;
        var dy = by - ay;
        var lengthSquared = dx * dx + dy * dy;
        var t = lengthSquared == 0 ? 0 : Math.Clamp(((x - ax) * dx + (y - ay) * dy) / lengthSquared, 0, 1);
        return Math.Sqrt(Square(x - (ax + t * dx)) + Square(y - (ay + t * dy)));
    }

    private static double Square(double value) => value * value;
}
