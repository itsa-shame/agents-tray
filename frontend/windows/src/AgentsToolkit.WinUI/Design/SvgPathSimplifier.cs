using System.Globalization;

namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     Turns parsed SVG path segments into absolute <c>M L C Z</c>: relative coordinates are resolved,
///     H/V become lines, S/Q/T become cubic curves, and arcs become one cubic curve per quarter turn or
///     less, with radii scaled up when they cannot reach the end point (SVG 1.1 F.6.5 and F.6.6).
/// </summary>
internal static class SvgPathSimplifier
{
    private const double QuarterTurn = Math.PI / 2;
    private const double Tolerance = 1e-9;

    public static string Simplify(IReadOnlyList<PathSegment> segments)
    {
        var state = new State();
        foreach (var segment in segments) state.Take(segment);

        return string.Join(' ', state.Tokens);
    }

    private static string Format(double value)
    {
        var rounded = Math.Round(value, 4);
        return (rounded == 0 ? 0 : rounded).ToString("0.####", CultureInfo.InvariantCulture);
    }

    private readonly record struct Point(double X, double Y)
    {
        public static Point operator +(Point a, Point b)
        {
            return new Point(a.X + b.X, a.Y + b.Y);
        }

        public static Point operator -(Point a, Point b)
        {
            return new Point(a.X - b.X, a.Y - b.Y);
        }

        public static Point operator *(double k, Point p)
        {
            return new Point(k * p.X, k * p.Y);
        }

        /// <summary>This point mirrored through <paramref name="center" />.</summary>
        public Point ReflectedAbout(Point center)
        {
            return center + (center - this);
        }
    }

    private sealed class State
    {
        private Point _current;
        private Point? _lastCubicControl;
        private Point? _lastQuadControl;
        private Point _start;

        public List<string> Tokens { get; } = [];

        public void Take(PathSegment segment)
        {
            var command = char.ToUpperInvariant(segment.Command);
            var origin = char.IsLower(segment.Command) ? _current : new Point(0, 0);
            var a = segment.Args;

            Point At(int i)
            {
                return origin + new Point(a[i], a[i + 1]);
            }

            Point? cubicControl = null;
            Point? quadControl = null;
            switch (command)
            {
                case 'M':
                    _current = _start = At(0);
                    Emit('M', _current);
                    break;
                case 'L':
                    LineTo(At(0));
                    break;
                case 'H':
                    LineTo(new Point(a[0] + origin.X, _current.Y));
                    break;
                case 'V':
                    LineTo(new Point(_current.X, a[0] + origin.Y));
                    break;
                case 'C':
                    cubicControl = CurveTo(At(0), At(2), At(4));
                    break;
                case 'S':
                    cubicControl = CurveTo(_lastCubicControl?.ReflectedAbout(_current) ?? _current, At(0), At(2));
                    break;
                case 'Q':
                    quadControl = QuadTo(At(0), At(2));
                    break;
                case 'T':
                    quadControl = QuadTo(_lastQuadControl?.ReflectedAbout(_current) ?? _current, At(0));
                    break;
                case 'A':
                    ArcTo(a[0], a[1], a[2], a[3] != 0, a[4] != 0, At(5));
                    break;
                default:
                    Tokens.Add("Z");
                    _current = _start;
                    break;
            }

            _lastCubicControl = cubicControl;
            _lastQuadControl = quadControl;
        }

        private void Emit(char command, params Point[] points)
        {
            Tokens.Add(command.ToString());
            foreach (var point in points)
            {
                Tokens.Add(Format(point.X));
                Tokens.Add(Format(point.Y));
            }
        }

        private void LineTo(Point end)
        {
            Emit('L', end);
            _current = end;
        }

        /// <returns>The second control point, which a following S mirrors.</returns>
        private Point CurveTo(Point control1, Point control2, Point end)
        {
            Emit('C', control1, control2, end);
            _current = end;
            return control2;
        }

        /// <returns>The quadratic control point, which a following T mirrors.</returns>
        private Point QuadTo(Point control, Point end)
        {
            var start = _current;
            CurveTo(start + 2.0 / 3 * (control - start), end + 2.0 / 3 * (control - end), end);
            return control;
        }

        private void ArcTo(double rx, double ry, double rotationDegrees, bool largeArc, bool sweep, Point end)
        {
            if (Math.Abs(end.X - _current.X) < Tolerance && Math.Abs(end.Y - _current.Y) < Tolerance) return;

            if (rx == 0 || ry == 0)
            {
                LineTo(end);
                return;
            }

            var arc = Arc.Through(_current, end, Math.Abs(rx), Math.Abs(ry), rotationDegrees * Math.PI / 180, largeArc,
                sweep);
            var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(arc.Sweep) / QuarterTurn - Tolerance));
            var step = arc.Sweep / count;
            var handle = 4.0 / 3 * Math.Tan(step / 4);
            for (var i = 0; i < count; i++)
            {
                var from = arc.StartAngle + i * step;
                var to = from + step;
                var target = i == count - 1 ? end : arc.PointAt(to);
                CurveTo(arc.PointAt(from) + handle * arc.TangentAt(from), target - handle * arc.TangentAt(to), target);
            }
        }
    }

    /// <summary>An elliptical arc in center form (SVG 1.1 F.6.5), radii already scaled to fit (F.6.6).</summary>
    private readonly record struct Arc(
        Point Center,
        double Rx,
        double Ry,
        double Cos,
        double Sin,
        double StartAngle,
        double Sweep)
    {
        public static Arc Through(Point from, Point to, double rx, double ry, double rotation, bool largeArc,
            bool sweep)
        {
            var (cos, sin) = (Math.Cos(rotation), Math.Sin(rotation));
            var half = 0.5 * (from - to);
            var p = new Point(cos * half.X + sin * half.Y, -sin * half.X + cos * half.Y);
            var lambda = p.X * p.X / (rx * rx) + p.Y * p.Y / (ry * ry);
            if (lambda > 1)
            {
                rx *= Math.Sqrt(lambda);
                ry *= Math.Sqrt(lambda);
            }

            var numerator = rx * rx * ry * ry - rx * rx * p.Y * p.Y - ry * ry * p.X * p.X;
            var denominator = rx * rx * p.Y * p.Y + ry * ry * p.X * p.X;
            var k = Math.Sqrt(Math.Max(0, numerator / denominator)) * (largeArc == sweep ? -1 : 1);
            var c = new Point(k * rx * p.Y / ry, -k * ry * p.X / rx);
            var mid = 0.5 * (from + to);
            var center = new Point(cos * c.X - sin * c.Y + mid.X, sin * c.X + cos * c.Y + mid.Y);
            var u = new Point((p.X - c.X) / rx, (p.Y - c.Y) / ry);
            var v = new Point((-p.X - c.X) / rx, (-p.Y - c.Y) / ry);
            var start = Angle(new Point(1, 0), u);
            var delta = Angle(u, v);
            if (!sweep && delta > 0)
                delta -= 2 * Math.PI;
            else if (sweep && delta < 0) delta += 2 * Math.PI;

            return new Arc(center, rx, ry, cos, sin, start, delta);
        }

        public Point PointAt(double angle)
        {
            var (x, y) = (Rx * Math.Cos(angle), Ry * Math.Sin(angle));
            return Center + new Point(Cos * x - Sin * y, Sin * x + Cos * y);
        }

        /// <summary>The derivative of <see cref="PointAt" />: the curve handles point along it.</summary>
        public Point TangentAt(double angle)
        {
            var (x, y) = (-Rx * Math.Sin(angle), Ry * Math.Cos(angle));
            return new Point(Cos * x - Sin * y, Sin * x + Cos * y);
        }

        private static double Angle(Point u, Point v)
        {
            return Math.Atan2(u.X * v.Y - u.Y * v.X, u.X * v.X + u.Y * v.Y);
        }
    }
}