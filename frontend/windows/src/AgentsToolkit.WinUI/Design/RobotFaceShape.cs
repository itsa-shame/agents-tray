namespace AgentsToolkit.WinUI.Design;

/// <summary>What a face cuts out of the head: strokes with round ends, and round eyes (an open mouth is one too).</summary>
public sealed record RobotFaceShape(
    (double X1, double Y1, double X2, double Y2, double Width)[] Strokes,
    RobotEye[] Eyes)
{
    private const double LeftEye = 5;
    private const double RightEye = 11;
    private const double RollingEyeY = 11.5;
    private const double RollingEyeRadius = 2.4;

    private static readonly RobotFaceShape Mark = new(RobotMark.Face, []);

    private static readonly RobotFaceShape Neutral = new(
        [(3.75, 10.5, 6.25, 10.5, 1.4), (9.75, 10.5, 12.25, 10.5, 1.4), (6.9, 13, 9.1, 13, 1.2)], []);

    private static readonly RobotFaceShape Surprised = new([],
    [
        new RobotEye(LeftEye, 11, 2.35, PupilHalf: 0.75), new RobotEye(RightEye, 11, 2.35, PupilHalf: 0.75),
        new RobotEye(8, 13.6, 0.9)
    ]);

    // The pupils move by whole units of the grid, so they stay sharp in a 16 px icon.
    private static readonly RobotFaceShape EyesDown = Looking(0, 0.5);
    private static readonly RobotFaceShape EyesLeft = Looking(-1, 0.5);
    private static readonly RobotFaceShape EyesUpLeft = Looking(-1, -0.5);
    private static readonly RobotFaceShape EyesUp = Looking(0, -1.1);
    private static readonly RobotFaceShape EyesUpRight = Looking(1, -0.5);
    private static readonly RobotFaceShape EyesRight = Looking(1, 0.5);

    public static RobotFaceShape Of(RobotFace face)
    {
        return face switch
        {
            RobotFace.Neutral => Neutral,
            RobotFace.Surprised => Surprised,
            RobotFace.EyesDown => EyesDown,
            RobotFace.EyesLeft => EyesLeft,
            RobotFace.EyesUpLeft => EyesUpLeft,
            RobotFace.EyesUp => EyesUp,
            RobotFace.EyesUpRight => EyesUpRight,
            RobotFace.EyesRight => EyesRight,
            _ => Mark
        };
    }

    /// <summary>Whether a point of the 16×16 design grid is cut out of the head.</summary>
    public bool Cuts(double x, double y)
    {
        return Strokes.Any(line =>
                   MarkGeometry.DistanceToSegment(x, y, line.X1, line.Y1, line.X2, line.Y2) <= line.Width / 2)
               || Eyes.Any(eye => eye.Cuts(x, y));
    }

    private static RobotFaceShape Looking(double x, double y)
    {
        return new RobotFaceShape([],
        [
            new RobotEye(LeftEye, RollingEyeY, RollingEyeRadius, x, y, 1),
            new RobotEye(RightEye, RollingEyeY, RollingEyeRadius, x, y, 1)
        ]);
    }
}
