namespace AgentsToolkit.WinUI.Design;

internal static class MarkGeometry
{
    public static bool InCircle(double x, double y, double cx, double cy, double r)
    {
        return Square(x - cx) + Square(y - cy) <= r * r;
    }

    public static bool InRoundedRect(double x, double y, double left, double top, double right, double bottom, double r)
    {
        if (x < left || x > right || y < top || y > bottom) return false;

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
            if ((bx - ax) * (y - ay) - (by - ay) * (x - ax) < 0) return false;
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

    private static double Square(double value)
    {
        return value * value;
    }
}