namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>
///     Which way the card opens from the tray icon, and so the order of its sections: the end next to the tray holds the
///     gear, the far end the launch line ("New agent").
/// </summary>
public enum CardDirection
{
    /// <summary>
    ///     From a tray at the bottom of the screen (the usual Windows taskbar, a bottom panel; a taskbar on the left or right
    ///     keeps its tray at the bottom too): the launch line at the top, the gear at the bottom.
    /// </summary>
    Upward,

    /// <summary>
    ///     From a tray at the top (macOS's menu bar, GNOME's top bar, a Windows taskbar moved to the top): the sections in
    ///     reverse order, the gear at the top and the launch line at the bottom.
    /// </summary>
    Downward
}