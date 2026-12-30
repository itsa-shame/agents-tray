namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The tray icon's face and lamp for what the agents do, tick by tick. A waiting agent comes first: a surprised face
///     under a pulsing lamp; a working one rolls the eyes once in two seconds; otherwise nothing moves.
/// </summary>
public static class TrayAnimation
{
    public static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(150);

    private const double WaitingLamp = 0.2;
    private const double FinishedLamp = 0.18;

    private static readonly RobotFace[] Roll =
    [
        RobotFace.EyesDown, RobotFace.EyesDown, RobotFace.EyesDown, RobotFace.EyesDown, RobotFace.EyesDown,
        RobotFace.EyesDown, RobotFace.EyesDown, RobotFace.EyesLeft, RobotFace.EyesUpLeft, RobotFace.EyesUp,
        RobotFace.EyesUpRight, RobotFace.EyesRight, RobotFace.EyesRight
    ];

    private static readonly double[] Pulse =
        [0.165, 0.165, 0.18, 0.195, 0.21, 0.21, 0.21, 0.21, 0.195, 0.18, 0.165, 0.165];

    /// <summary>Whether the icon changes from tick to tick.</summary>
    public static bool Moves(TrayIconState state)
    {
        return state.Waiting > 0 || state.Working > 0;
    }

    /// <summary>The icon at a tick (0, 1, 2…).</summary>
    public static TrayIconState At(TrayIconState state, int tick)
    {
        return state with
        {
            Face = state is { Waiting: 0, Working: > 0 } ? Roll[tick % Roll.Length] : StillFace(state),
            Lamp = state.Waiting > 0 ? Pulse[tick % Pulse.Length] : StillLamp(state)
        };
    }

    /// <summary>The icon without motion: idle agents, or a desktop with its animations turned off.</summary>
    public static TrayIconState Still(TrayIconState state)
    {
        return state with { Face = StillFace(state), Lamp = StillLamp(state) };
    }

    private static RobotFace StillFace(TrayIconState state)
    {
        return state switch
        {
            { Sessions: 0 } => RobotFace.Mark,
            { Waiting: > 0 } => RobotFace.Surprised,
            { Working: > 0 } => RobotFace.EyesDown,
            _ => RobotFace.Neutral
        };
    }

    private static double StillLamp(TrayIconState state)
    {
        return state.Waiting > 0 ? WaitingLamp : state.Finished > 0 ? FinishedLamp : 0;
    }
}
