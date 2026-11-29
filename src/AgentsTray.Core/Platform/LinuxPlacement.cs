namespace AgentsTray.Core.Platform;

/// <summary>A rectangle in X11 screen pixels: origin at the top left, y down.</summary>
public readonly record struct PixelRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool Contains(double x, double y) => x >= X && x < Right && y >= Y && y < Bottom;
}

/// <summary>
/// Where the Linux card goes. Wayland gives an app no say in where its window appears, and GNOME has no layer-shell, so
/// on GNOME the app runs on X11 (XWayland), where a window can ask for its position and Mutter honours it.
/// </summary>
public static class LinuxPlacement
{
    /// <summary>
    /// Whether GTK should use its X11 backend: on a GNOME Wayland session with XWayland, unless the user chose a backend
    /// (GDK_BACKEND). Hyprland places the card by its window rules (README); other desktops keep GTK's own choice.
    /// </summary>
    public static bool PrefersX11(string? currentDesktop, string? sessionType, string? display, string? gdkBackend)
    {
        var desktops = (currentDesktop ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Equals(sessionType, "wayland", StringComparison.OrdinalIgnoreCase)
               && !string.IsNullOrEmpty(display)
               && string.IsNullOrEmpty(gdkBackend)
               && desktops.Any(desktop => desktop.Equals("GNOME", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The card's top-left corner: centred under the tray icon that was clicked, <paramref name="gap"/> below a top panel
    /// (above a bottom one), and at least <paramref name="margin"/> inside the work area. Without a click (or the
    /// panel's (0, 0) for "unknown") it goes to the top right, where GNOME keeps its tray.
    /// </summary>
    /// <param name="workArea">The monitor's work area: the screen without panels and docks.</param>
    public static (double X, double Y) TopLeft(PixelRect workArea, (double X, double Y)? click, double width, double height, double gap,
        double margin)
    {
        var known = click is { } point && (point.X != 0 || point.Y != 0) ? point : ((double X, double Y)?)null;
        var anchor = known?.X ?? workArea.Right - margin - width / 2;
        var x = Math.Max(workArea.X + margin, Math.Min(anchor - width / 2, workArea.Right - margin - width));
        var belowTopPanel = known is not { } at || at.Y < workArea.Y + workArea.Height / 2;
        var y = belowTopPanel ? workArea.Y + gap : workArea.Bottom - gap - height;
        return (x, Math.Max(workArea.Y + margin, y));
    }
}
