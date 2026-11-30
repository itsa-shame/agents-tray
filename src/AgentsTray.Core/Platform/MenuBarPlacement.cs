namespace AgentsTray.Core.Platform;

/// <summary>A rectangle in AppKit screen coordinates: points, origin at the bottom left of the primary screen, y up.</summary>
public readonly record struct ScreenRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Top => Y + Height;

    public double MidX => X + Width / 2;

    public bool IsEmpty => !(Width > 0 && Height > 0);
}

/// <summary>
///     Where the macOS card goes: under its menu-bar icon like a menu-bar extra's panel, in AppKit coordinates.
///     Mac Catalyst draws the app in its own points, which the iPad idiom scales to 77 % of an AppKit point, so
///     sizes cross between the two with <see cref="AppKitPerPoint" />.
/// </summary>
public static class MenuBarPlacement
{
    /// <summary>AppKit points per app point in the iPad idiom ("Scale Interface to Match iPad").</summary>
    public const double PadIdiomScale = 0.77;

    private const double MinScale = 0.5;
    private const double MaxScale = 1.5;

    /// <summary>
    ///     The top-left corner (x and the top edge's y) of a panel <paramref name="width" /> wide: centred under the
    ///     icon, <paramref name="gap" /> below the menu bar (the icon's bottom or the visible frame's top, whichever
    ///     is lower) and at least <paramref name="margin" /> inside the visible frame; at its right end without an icon.
    /// </summary>
    /// <param name="visible">The visible frame (without menu bar and Dock) of the screen whose menu bar holds the icon.</param>
    public static (double X, double Top) TopLeft(ScreenRect visible, ScreenRect? icon, double width, double gap,
        double margin)
    {
        var anchor = icon is { IsEmpty: false } frame ? frame.MidX : visible.Right - margin - width / 2;
        var x = Math.Max(visible.X + margin, Math.Min(anchor - width / 2, visible.Right - margin - width));
        return (x, MenuBarBottom(visible, icon) - gap);
    }

    /// <summary>The tallest panel that fits between the menu bar and the visible frame's bottom, in app points.</summary>
    public static double MaxHeight(ScreenRect visible, ScreenRect? icon, double gap, double margin,
        double appKitPerPoint)
    {
        return Math.Max(0, MenuBarBottom(visible, icon) - gap - (visible.Y + margin)) / appKitPerPoint;
    }

    /// <summary>
    ///     AppKit points per app point: the window's AppKit width over its width in app points when that ratio is
    ///     sane, else the idiom's (1 for the Mac idiom, <see cref="PadIdiomScale" /> for the iPad idiom).
    /// </summary>
    public static double AppKitPerPoint(double appKitWidth, double appWidth, bool macIdiom)
    {
        var measured = appWidth > 0 ? appKitWidth / appWidth : double.NaN;
        return measured is >= MinScale and <= MaxScale ? measured : macIdiom ? 1 : PadIdiomScale;
    }

    private static double MenuBarBottom(ScreenRect visible, ScreenRect? icon)
    {
        return icon is { IsEmpty: false } frame ? Math.Min(frame.Y, visible.Top) : visible.Top;
    }
}