using AgentsTray.App.Linux.Interop;
using AgentsTray.App.Linux.Tray.StatusNotifier;
using AgentsTray.UI.Common.Platform;
using Microsoft.Extensions.Logging;

using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Card;

/// <summary>
///     The card as an undecorated GTK window. On X11 (GNOME runs the app on XWayland, see
///     <see cref="LinuxPlacement.PrefersX11" />) the card asks for its place under the clicked tray icon; on Wayland the
///     compositor places windows, so the card goes where it puts a new window (README: a Hyprland rule floats it next to
///     the bar).
/// </summary>
internal sealed class CardWindow(ILogger<CardWindow> logger)
{
    /// <summary>Between the panel and the card, and the least distance to the work area's edges (logical pixels).</summary>
    private const double CardGap = 8;

    private const double CardMargin = 8;

    /// <summary>How long a show may wait for Mutter to take the card on (<see cref="X11Windows.WaitUntilManaged" />).</summary>
    private static readonly TimeSpan ManageWait = TimeSpan.FromMilliseconds(200);

    private readonly CardSurfaceLayout _layout = new();

    /// <summary>The last click on the tray icon the panel reported; the icon stays put, so later shows use it too.</summary>
    private (double X, double Y)? _lastClick;

    /// <summary>Keeps where the tray icon was clicked, when the panel reported it.</summary>
    public void RememberClick(TrayClick click)
    {
        if (click.IsKnown) _lastClick = (click.X, click.Y);
    }

    public void Style(Microsoft.Maui.Controls.Window window)
    {
        if (window.Native() is { } native)
        {
            native.SetDecorated(false);
            native.SetResizable(false);
            native.SetTitle("Agents");
        }
    }

    public double MaxHeight(Microsoft.Maui.Controls.Window window)
    {
        if (window.Native() is { } native && X11Windows.IsX11(native) &&
            X11Windows.WorkArea(native, _lastClick) is { } area) return area.Height - CardGap - CardMargin;

        var display = DeviceDisplayHeight();
        return display > 0 ? display - 96 : 900;
    }

    /// <summary>
    ///     X11: the side <see cref="Place" /> puts the card on (the clicked icon's half of the work area); else
    ///     downward.
    /// </summary>
    public CardDirection Direction(Microsoft.Maui.Controls.Window window)
    {
        var area = window.Native() is { } native && X11Windows.IsX11(native)
            ? X11Windows.WorkArea(native, _lastClick)
            : null;
        return LinuxPlacement.Direction(area, _lastClick);
    }

    /// <summary>
    ///     Sizes the card and shows it; opened from the tray, <paramref name="activationToken" /> (the panel's) lets the
    ///     compositor give the card the focus.
    /// </summary>
    public void Show(Microsoft.Maui.Controls.Window window, Size size, string? activationToken)
    {
        Resize(window, size);
        if (window.Native() is not { } native) return;

        if (activationToken is { Length: > 0 }) native.SetStartupId(activationToken);

        if (!X11Windows.IsX11(native))
        {
            native.Present();
            return;
        }

        native.Realize();
        Place(native, size, true);
        native.Present();
        // Mutter may have centred it after all (GTK's idle rewrites the hints right after the map): move it again once
        // Mutter has it, before GTK draws its first frame.
        var managed = X11Windows.WaitUntilManaged(native, ManageWait, out var waited);
        Place(native, size, false);
        if (!managed)
            logger.LogInformation("card: the window manager had not taken the card on after {Waited:0} ms",
                waited.TotalMilliseconds);
    }

    /// <summary>
    ///     The surface carries the size (CardSurfaceLayout); the card measures what is inside the surface
    ///     (CardPage.DesiredHeight), so this request never feeds back into the next one.
    /// </summary>
    public void Resize(Microsoft.Maui.Controls.Window window, Size size)
    {
        _layout.Resize(window, size);
        window.Width = size.Width;
        window.Height = size.Height;
        // Above a bottom panel the card's top moves with its height.
        if (window.Native() is { } native && native.GetVisible() && X11Windows.IsX11(native))
            Place(native, size, false);
    }

    public void Hide(Microsoft.Maui.Controls.Window window)
    {
        window.Native()?.SetVisible(false);
    }

    /// <summary>
    ///     X11: the card's place under the clicked icon (<see cref="LinuxPlacement.TopLeft" />), asked for before it is
    ///     mapped.
    /// </summary>
    private void Place(Window native, Size size, bool log)
    {
        if (X11Windows.WorkArea(native, _lastClick) is not { } area) return;

        var (x, y) = LinuxPlacement.TopLeft(area, _lastClick, size.Width, size.Height, CardGap, CardMargin);
        X11Windows.Place(native, x, y);
        if (log)
            logger.LogInformation(
                "card: placed at {X:0},{Y:0} (X11), work area {AreaX:0},{AreaY:0} {AreaWidth:0}x{AreaHeight:0}, click {Click}",
                x, y, area.X, area.Y, area.Width, area.Height, _lastClick is { } c ? $"{c.X:0},{c.Y:0}" : "unknown");
    }

    private static double DeviceDisplayHeight()
    {
        try
        {
            var info = DeviceDisplay.Current.MainDisplayInfo;
            return info.Density > 0 ? info.Height / info.Density : 0;
        }
        catch (NotImplementedException)
        {
            return 0;
        }
    }
}
