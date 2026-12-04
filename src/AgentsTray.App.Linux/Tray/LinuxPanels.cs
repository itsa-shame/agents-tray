namespace AgentsTray.App.Linux.Tray;

/// <summary>
///     Whether the panel that hosts the tray icon (StatusNotifierItem) on a Linux desktop is light, so the
///     icon's mark is drawn dark. No API reports a panel's colour, so it goes by the desktop
///     (XDG_CURRENT_DESKTOP, a colon-separated list): GNOME Shell's top bar (also Ubuntu's and Unity's) is
///     dark in the light and the dark style alike, so a mark drawn for the light app theme vanished on it.
///     KDE Plasma's panel follows the colour scheme like the apps do; elsewhere (Waybar and other bars) the
///     app theme is the best guess.
/// </summary>
public static class LinuxPanels
{
    private static readonly string[] AlwaysDark = ["GNOME", "Unity"];

    public static bool IsLight(string? currentDesktop, bool lightApps)
    {
        var desktops =
            (currentDesktop ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var darkBar = desktops.Any(desktop => AlwaysDark.Contains(desktop, StringComparer.OrdinalIgnoreCase));
        return !darkBar && lightApps;
    }
}