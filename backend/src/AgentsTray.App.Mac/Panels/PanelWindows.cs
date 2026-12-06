using AgentsTray.App.Mac.Interop;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.Logging;
using UIKit;

using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Panels;

/// <summary>
///     The panel windows on macOS (settings, history): each a second Catalyst scene (Info.plist allows several), a normal
///     titled window that closes (its close button, Cmd+W, Esc) but does not minimize or zoom (the app has no Dock icon to
///     come back from), at least as large as its page, centred on the screen when it opens and brought in front of other
///     apps. Catalyst makes the scene's NSWindow only after the scene connects, so the window is looked for every 100 ms
///     before it is styled and ordered in.
/// </summary>
internal sealed class PanelWindows(ILogger<PanelWindows> logger) : IDisposable
{
    /// <summary>A panel window is open: hiding the card must not hide the app (it would take that window along).</summary>
    public bool AnyOpen => _open.Count > 0;

    private const int SearchAttempts = 50;
    private const nuint MiniaturizableMask = 1 << 2; // NSWindowStyleMaskMiniaturizable
    private const nint MiniaturizeButton = 1; // NSWindowMiniaturizeButton
    private const nint ZoomButton = 2; // NSWindowZoomButton
    private static readonly TimeSpan SearchInterval = TimeSpan.FromMilliseconds(100);

    private readonly HashSet<Window> _open = [];
    private NSObject? _closeObserver;

    public void Dispose()
    {
        if (_closeObserver is not null) NSNotificationCenter.DefaultCenter.RemoveObserver(_closeObserver);

        _closeObserver = null;
    }

    /// <summary>
    ///     A panel window's NSWindow is closing (close button, Cmd+W, performClose:): Catalyst gives MAUI no Destroying for
    ///     it, so the window is forgotten here and reported.
    /// </summary>
    public event EventHandler<Window>? Closed;

    /// <summary>
    ///     Remembers <paramref name="window" /> until it is destroyed or the system closes it; called again on theme
    ///     changes, which change nothing here.
    /// </summary>
    public void Track(Window window)
    {
        _closeObserver ??= NSNotificationCenter.DefaultCenter.AddObserver(
            new NSString("NSWindowWillCloseNotification"), OnWindowWillClose);
        if (_open.Add(window)) window.Destroying += (_, _) => _open.Remove(window);
    }

    /// <summary>The open panel window whose NSWindow is <paramref name="nsWindow" /> (the key window, for Esc), if any.</summary>
    public Window? Owning(IntPtr nsWindow)
    {
        return nsWindow == IntPtr.Zero ? null : _open.FirstOrDefault(window => window.NSWindow() == nsWindow);
    }

    /// <summary>
    ///     Sizes the window to <paramref name="size" /> (also its minimum: the page is laid out for it), centres it on its
    ///     screen through a geometry request (scene coordinates: the screen's own points), unhides and activates the app and
    ///     orders the window in front once its NSWindow exists.
    /// </summary>
    public void Show(Window window, Size size, Action? shown = null)
    {
        if (window.Scene() is not { } scene) return;

        var wanted = new CGSize(size.Width, size.Height);
        if (scene.SizeRestrictions is { } restrictions) restrictions.MinimumSize = wanted;

        var screen = scene.Screen.Bounds;
        var frame = new CGRect(Math.Max(0, (screen.Width - wanted.Width) / 2),
            Math.Max(0, (screen.Height - wanted.Height) / 2), wanted.Width, wanted.Height);
        scene.RequestGeometryUpdate(new UIWindowSceneGeometryPreferencesMac(frame), error =>
            logger.LogError("panel window: geometry update refused: {Error}", error.LocalizedDescription));
        if (IsTrue(SharedApp, "isHidden")) Send(SharedApp, Sel("unhide:"), IntPtr.Zero);

        ActivateApp();
        OrderFront(window, shown);
    }

    /// <summary>
    ///     Closes the window the way its close button does (<c>performClose:</c> on its NSWindow): Catalyst then ends the
    ///     scene and MAUI raises Destroying. MAUI's own CloseWindow (a scene-destruction request) left the window on screen
    ///     with its content gone, white. A window whose NSWindow Catalyst has not made yet is looked for as in
    ///     <see cref="Show" />; when none turns up, MAUI's way is the fallback.
    /// </summary>
    public void Close(Window window)
    {
        var attempts = 0;
        if (TryClose(window)) return;

        window.Dispatcher.StartTimer(SearchInterval, () =>
        {
            if (TryClose(window)) return false;

            if (++attempts < SearchAttempts) return true;

            logger.LogError("window: no NSWindow to close after {Waited:0} ms; asking MAUI",
                attempts * SearchInterval.TotalMilliseconds);
            Application.Current?.CloseWindow(window);
            return false;
        });
    }

    /// <summary>
    ///     The settings window closed by its close button or Cmd+W kept its draft and its MAUI window: no Destroying came.
    ///     An open window that is not there would also keep the app from hiding with the card (the focus did not go back).
    /// </summary>
    private void OnWindowWillClose(NSNotification notification)
    {
        if (notification.Object is not { } closing || Owning(closing.Handle) is not { } window) return;

        logger.LogInformation("panel window: closed by the system");
        _open.Remove(window);
        Closed?.Invoke(this, window);
    }

    private static bool TryClose(Window window)
    {
        var nsWindow = window.NSWindow();
        if (nsWindow == IntPtr.Zero) return false;

        Send(nsWindow, Sel(RespondsTo(nsWindow, "performClose:") ? "performClose:" : "close"), IntPtr.Zero);
        return true;
    }

    /// <summary>Orders the window in front once its NSWindow exists, then calls <paramref name="shown" />.</summary>
    private void OrderFront(Window window, Action? shown)
    {
        var attempts = 0;
        window.Dispatcher.StartTimer(SearchInterval, () =>
        {
            var nsWindow = window.NSWindow();
            if (nsWindow == IntPtr.Zero)
            {
                if (++attempts < SearchAttempts) return true;

                logger.LogError("panel window: no NSWindow after {Waited:0} ms",
                    attempts * SearchInterval.TotalMilliseconds);
                return false;
            }

            Style(nsWindow);
            Send(nsWindow, Sel("makeKeyAndOrderFront:"), IntPtr.Zero);
            logger.LogInformation("panel window: shown, {Frame} (AppKit)", ScreenRectOf(nsWindow, "frame"));
            shown?.Invoke();
            return false;
        });
    }

    /// <summary>No minimize (the app has no Dock icon) and no zoom; the close button stays.</summary>
    private static void Style(IntPtr nsWindow)
    {
        if (RespondsTo(nsWindow, "styleMask") && RespondsTo(nsWindow, "setStyleMask:"))
        {
            var mask = SendReturnNUInt(nsWindow, Sel("styleMask"));
            if ((mask & MiniaturizableMask) != 0) SendNUInt(nsWindow, Sel("setStyleMask:"), mask & ~MiniaturizableMask);
        }

        if (!RespondsTo(nsWindow, "standardWindowButton:")) return;

        foreach (var kind in new[] { MiniaturizeButton, ZoomButton })
        {
            var button = SendNInt(nsWindow, Sel("standardWindowButton:"), kind);
            if (button != IntPtr.Zero) SendBool(button, Sel("setHidden:"), true);
        }
    }
}
