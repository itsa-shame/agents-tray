namespace AgentsToolkit.WinUI.Design;

/// <summary>The faces the robot can make: its own, and the ones the tray icon tells the agents' state with.</summary>
public enum RobotFace
{
    /// <summary>The app's mark, &gt;_&lt;.</summary>
    Mark,

    /// <summary>-_-: nobody works, nobody asks.</summary>
    Neutral,

    /// <summary>Wide eyes and an open mouth: an agent waits for the user.</summary>
    Surprised,

    /// <summary>Open eyes at rest, between two rolls.</summary>
    EyesDown,
    EyesLeft,
    EyesUpLeft,
    EyesUp,
    EyesUpRight,
    EyesRight
}
