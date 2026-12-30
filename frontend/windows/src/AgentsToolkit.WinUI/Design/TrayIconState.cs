namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     What the tray icon shows: the robot head and, with sessions running, a count badge. <see cref="Face" /> and
///     <see cref="Lamp" /> follow from the counts and the tick: <see cref="TrayAnimation" /> sets them.
/// </summary>
/// <param name="Size">Pixels per side.</param>
/// <param name="LightPanel">The taskbar or panel is light, so the mark is dark.</param>
/// <param name="Template">macOS menu-bar template: only alpha counts (the system colours it).</param>
/// <param name="Mark">
///     The mark's own colour (a window's title-bar icon, like the card's accent mark); null = panel
///     contrast.
/// </param>
public sealed record TrayIconState(
    int Size,
    int Sessions,
    int Working,
    bool LightPanel,
    Rgba Accent,
    bool Template = false,
    Rgba? Mark = null)
{
    /// <summary>The sessions that wait for the user's answer.</summary>
    public int Waiting { get; init; }

    /// <summary>The sessions whose turn ended since the user last looked.</summary>
    public int Finished { get; init; }

    public RobotFace Face { get; init; }

    /// <summary>
    ///     The radius of the lamp on the left antenna, in shares of the icon's side; 0 = no lamp. Yellow for a waiting
    ///     session, else green.
    /// </summary>
    public double Lamp { get; init; }
}
