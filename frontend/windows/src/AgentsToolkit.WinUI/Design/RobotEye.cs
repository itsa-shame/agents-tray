namespace AgentsToolkit.WinUI.Design;

/// <summary>A round hole of a face with a square pupil left in it, in the mark's 16×16 grid.</summary>
/// <param name="PupilX">The pupil's centre from the eye's.</param>
/// <param name="PupilHalf">Half the pupil's side; 0 = an empty hole (an open mouth).</param>
public readonly record struct RobotEye(
    double X,
    double Y,
    double Radius,
    double PupilX = 0,
    double PupilY = 0,
    double PupilHalf = 0)
{
    /// <summary>The pupil's corner radius for half its side: square enough to stay crisp at 16 px.</summary>
    private const double PupilCorner = 0.45;

    /// <summary>Whether a point is cut out: inside the hole and not in the pupil.</summary>
    public bool Cuts(double x, double y)
    {
        if (!MarkGeometry.InCircle(x, y, X, Y, Radius)) return false;

        if (PupilHalf <= 0) return true;

        var centerX = X + PupilX;
        var centerY = Y + PupilY;
        return !MarkGeometry.InRoundedRect(x, y, centerX - PupilHalf, centerY - PupilHalf, centerX + PupilHalf,
            centerY + PupilHalf, PupilHalf * PupilCorner);
    }
}
