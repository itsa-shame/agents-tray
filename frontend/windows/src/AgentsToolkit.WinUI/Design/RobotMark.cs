namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The app's mark: a robot head with big antennas whose face is a prompt, &gt;_&lt;, on a 16×16 grid (head
///     minus the face's strokes, antenna stems with balls). The tray icon rasterizes it; the card draws <see cref="PathData" />.
/// </summary>
public static class RobotMark
{
    public const double DesignSize = 16;

    /// <summary>
    ///     Path markup for XAML (F1 = non-zero fill): the head and antennas run clockwise and the face
    ///     counter-clockwise, so the face becomes holes while overlapping parts stay filled.
    /// </summary>
    public const string PathData =
        "F1 M4.2,6.2 H11.8 A3.2,3.2 0 0 1 15,9.4 V11.8 A3.2,3.2 0 0 1 11.8,15 H4.2 A3.2,3.2 0 0 1 1,11.8 V9.4 A3.2,3.2 0 0 1 4.2,6.2 Z " +
        "M4.155,7.603 A0.75,0.75 0 0 0 3.245,8.797 L4.562,9.8 L3.245,10.803 A0.75,0.75 0 0 0 4.155,11.997 L6.255,10.397 A0.75,0.75 0 0 0 6.255,9.203 Z " +
        "M11.845,7.603 L9.745,9.203 A0.75,0.75 0 0 0 9.745,10.397 L11.845,11.997 A0.75,0.75 0 0 0 12.755,10.803 L11.438,9.8 L12.755,8.797 A0.75,0.75 0 0 0 11.845,7.603 Z " +
        "M6.9,12.25 A0.65,0.65 0 0 0 6.9,13.55 L9.1,13.55 A0.65,0.65 0 0 0 9.1,12.25 Z " +
        "M4.168,7.523 L2.268,3.223 L3.732,2.577 L5.632,6.877 Z " +
        "M10.368,6.877 L12.268,2.577 L13.732,3.223 L11.832,7.523 Z " +
        "M0.9,2.6 A1.9,1.9 0 0 1 4.7,2.6 A1.9,1.9 0 0 1 0.9,2.6 Z " +
        "M11.3,2.6 A1.9,1.9 0 0 1 15.1,2.6 A1.9,1.9 0 0 1 11.3,2.6 Z";

    public static readonly (double Left, double Top, double Right, double Bottom, double Radius) Head = (1, 6.2, 15, 15, 3.2);

    /// <summary>The face's strokes with round ends, cut out of the head: the two chevrons, then the mouth.</summary>
    public static readonly (double X1, double Y1, double X2, double Y2, double Width)[] Face =
    [
        (3.7, 8.2, 5.8, 9.8, 1.5), (5.8, 9.8, 3.7, 11.4, 1.5),
        (12.3, 8.2, 10.2, 9.8, 1.5), (10.2, 9.8, 12.3, 11.4, 1.5),
        (6.9, 12.9, 9.1, 12.9, 1.3)
    ];

    public static readonly (double X, double Y, double R)[] Balls = [(2.8, 2.6, 1.9), (13.2, 2.6, 1.9)];

    /// <summary>Antenna stems from inside the head to the balls, 1.6 wide, as clockwise quads.</summary>
    public static readonly (double X, double Y)[][] Stems =
    [
        [(4.168, 7.523), (2.268, 3.223), (3.732, 2.577), (5.632, 6.877)],
        [(10.368, 6.877), (12.268, 2.577), (13.732, 3.223), (11.832, 7.523)]
    ];

    /// <summary>Whether a point of the 16×16 design grid is inked.</summary>
    public static bool Contains(double x, double y)
    {
        if (Balls.Any(ball => MarkGeometry.InCircle(x, y, ball.X, ball.Y, ball.R)) ||
            Stems.Any(stem => MarkGeometry.InConvexPolygon(x, y, stem))) return true;

        return MarkGeometry.InRoundedRect(x, y, Head.Left, Head.Top, Head.Right, Head.Bottom, Head.Radius)
               && !Face.Any(line =>
                   MarkGeometry.DistanceToSegment(x, y, line.X1, line.Y1, line.X2, line.Y2) <= line.Width / 2);
    }
}