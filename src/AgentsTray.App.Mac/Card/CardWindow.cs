using AgentsTray.App.Mac.Interop;
using AgentsTray.App.Mac.Tray;
using AgentsTray.UI.Common.Platform;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.Logging;
using UIKit;

using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Card;

/// <summary>
///     The card as a menu-bar panel under the status item (<see cref="CardPanel" />): no title bar, ordered in on a click
///     and out again on a second click, Esc or when another app becomes active. Catalyst makes the scene's NSWindow only
///     after the scene connects, and at times brings it back by itself while the card should be hidden; both are handled
///     here. <paramref name="status" /> is the menu-bar icon, null before the tray starts.
/// </summary>
internal sealed class CardWindow(Func<StatusItem?> status, ILogger<CardWindow> logger) : IDisposable
{
    /// <summary>Whether the card was asked to be on screen (between Show and Hide).</summary>
    public bool IsShown { get; private set; }

    private const double Gap = 6;
    private const double ScreenMargin = 8;
    private const int PanelSearchAttempts = 50;
    private static readonly TimeSpan PanelSearchInterval = TimeSpan.FromMilliseconds(100);
    private NSObject? _activeObserver;
    private NSObject? _keyObserver;
    private bool _panelMissingLogged;
    private NSObject? _resignObserver;
    private NSObject? _resizeObserver;
    private bool _searchingPanel;
    private Size _size;
    private Window? _window;

    public void Dispose()
    {
        foreach (var observer in new[] { _resignObserver, _resizeObserver, _activeObserver, _keyObserver })
            if (observer is not null)
                NSNotificationCenter.DefaultCenter.RemoveObserver(observer);

        _resignObserver = null;
        _resizeObserver = null;
        _activeObserver = null;
        _keyObserver = null;
    }

    /// <summary>Another app became active while the card was shown (NSApplicationDidResignActiveNotification).</summary>
    public event EventHandler? Deactivated;

    /// <summary>
    ///     Called when the card window is created (and on theme changes): hides the scene's title bar, watches for the
    ///     app losing the focus and, once Catalyst has made the NSWindow, turns it into the panel and orders it out
    ///     unless the card was asked for meanwhile.
    /// </summary>
    public void Style(Window window)
    {
        _window = window;
        HideTitlebar(window);
        Observe();
        var panel = window.NSWindow();
        if (panel != IntPtr.Zero)
            CardPanel.Style(panel);
        else
            SearchPanel(window);
    }

    public double MaxHeight(Window window)
    {
        return MenuBarPlacement.MaxHeight(VisibleFrame(), status()?.IconFrame(), Gap, ScreenMargin,
            AppKitPerPoint(window));
    }

    public void Show(Window window, Size size)
    {
        IsShown = true;
        _size = size;
        HideTitlebar(window);
        var panel = window.NSWindow();
        if (panel != IntPtr.Zero) CardPanel.Style(panel);

        Place(window, size);
        if (IsTrue(SharedApp, "isHidden")) Send(SharedApp, Sel("unhide:"), IntPtr.Zero);

        ActivateApp();
        if (panel == IntPtr.Zero)
        {
            logger.LogInformation("card: shown with the app; its NSWindow is not there yet");
            return;
        }

        ShowPanel(panel);
    }

    public void Resize(Window window, Size size)
    {
        _size = size;
        Place(window, size);
    }

    /// <summary>
    ///     Orders the card out; with <paramref name="hideApp" />, when the app is still the active one (a click on the icon,
    ///     Esc), hides the app too, so the focus goes back to the app that had it.
    /// </summary>
    public void Hide(Window window, bool hideApp)
    {
        IsShown = false;
        var panel = window.NSWindow();
        if (panel != IntPtr.Zero) CardPanel.Hide(panel);

        if (hideApp && (panel == IntPtr.Zero || IsTrue(SharedApp, "isActive")))
            Send(SharedApp, Sel("hide:"), IntPtr.Zero);
    }

    /// <summary>
    ///     Catalyst brings the card's window back by itself while the card should be hidden: a panel window opened again
    ///     left the card beside it (activating the app for that window, a scene restored). On the next turn of the UI loop, a
    ///     card that is on screen although not shown is ordered out again, and the reason logged.
    /// </summary>
    public void KeepHidden(string reason)
    {
        if (IsShown || _window is not { } window) return;

        window.Dispatcher.Dispatch(() =>
        {
            var panel = window.NSWindow();
            if (!IsShown && panel != IntPtr.Zero && IsTrue(panel, "isVisible"))
            {
                CardPanel.Hide(panel);
                logger.LogInformation("card: on screen while hidden ({Reason}); ordered out again", reason);
            }
        });
    }

    /// <summary>
    ///     Orders the panel in and logs where it landed: from <see cref="Show" />, and once the NSWindow is found after a
    ///     start with --show.
    /// </summary>
    private void ShowPanel(IntPtr panel)
    {
        CardPanel.Show(panel);
        var frame = CardPanel.Frame(panel);
        var state =
            $"visible {CardPanel.IsVisible(panel)}, key {CardPanel.IsKey(panel)}, app active {IsTrue(SharedApp, "isActive")}";
        if (CardPanel.IsVisible(panel))
            logger.LogInformation("card: shown at {X:0},{Top:0} (AppKit, top left) {Width:0}×{Height:0}, {State}",
                frame.X, frame.Top, frame.Width, frame.Height, state);
        else
            logger.LogError("card: ordered in but not on screen ({State})", state);
    }

    /// <summary>
    ///     The scene's own title bar off (Catalyst then draws the content up to the window's top edge). Applied again before
    ///     every show: MAUI's window controller sets the title visible when it is created.
    /// </summary>
    private static void HideTitlebar(Window window)
    {
        if (window.Scene()?.Titlebar is { } titlebar)
        {
            titlebar.TitleVisibility = UITitlebarTitleVisibility.Hidden;
            titlebar.Toolbar = null;
        }
    }

    /// <summary>The visible frame of the screen with the icon's menu bar, else of the main screen.</summary>
    private ScreenRect VisibleFrame()
    {
        return status()?.VisibleFrame() ?? ScreenRectOf(Send(Class("NSScreen"), Sel("mainScreen")), "visibleFrame");
    }

    /// <summary>AppKit points per card point: the iPad idiom draws the card at 77 %.</summary>
    private static double AppKitPerPoint(Window window)
    {
        var panel = window.NSWindow();
        var appWidth = window.Native()?.Bounds.Width ?? 0;
        var appKitWidth = panel == IntPtr.Zero ? 0 : CardPanel.Frame(panel).Width;
        return MenuBarPlacement.AppKitPerPoint(appKitWidth, appWidth,
            UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Mac);
    }

    /// <summary>
    ///     The size goes through UIKit (size restrictions and a geometry request that keeps the scene's origin, both in
    ///     card points); the place through AppKit, under the icon (<see cref="Pin" />), here and after every resize.
    /// </summary>
    private void Place(Window window, Size size)
    {
        if (window.Scene() is not { } scene) return;

        var wanted = new CGSize(size.Width, size.Height);
        Restrict(scene.SizeRestrictions, wanted);
        var origin = scene.EffectiveGeometry?.SystemFrame.Location ?? CGPoint.Empty;
        scene.RequestGeometryUpdate(new UIWindowSceneGeometryPreferencesMac(new CGRect(origin, wanted)), error =>
            logger.LogError("card: geometry update refused: {Error}", error.LocalizedDescription));

        var panel = window.NSWindow();
        if (panel != IntPtr.Zero)
        {
            Pin(panel);
        }
        else if (!_panelMissingLogged)
        {
            _panelMissingLogged = true;
            logger.LogInformation("card: no NSWindow yet, left where the system put it");
        }
    }

    /// <summary>Min = max = the card's size, the bound that loosens set first so the two never cross.</summary>
    private static void Restrict(UISceneSizeRestrictions? restrictions, CGSize size)
    {
        if (restrictions is null) return;

        if (size.Width > restrictions.MaximumSize.Width || size.Height > restrictions.MaximumSize.Height)
        {
            restrictions.MaximumSize = size;
            restrictions.MinimumSize = size;
        }
        else
        {
            restrictions.MinimumSize = size;
            restrictions.MaximumSize = size;
        }
    }

    /// <summary>Moves the panel under the icon at its current size (AppKit coordinates).</summary>
    private void Pin(IntPtr panel)
    {
        var frame = CardPanel.Frame(panel);
        var (x, top) = MenuBarPlacement.TopLeft(VisibleFrame(), status()?.IconFrame(), frame.Width, Gap, ScreenMargin);
        if (Math.Abs(frame.X - x) > 0.5 || Math.Abs(frame.Top - top) > 0.5) CardPanel.MoveTopLeft(panel, x, top);
    }

    /// <summary>
    ///     Reports another app becoming active while the card is shown (<see cref="Deactivated" />), keeps the card under
    ///     the icon whenever it resizes, and keeps a hidden card hidden when the app becomes active or the card's window
    ///     key on its own (<see cref="KeepHidden" />).
    /// </summary>
    private void Observe()
    {
        var center = NSNotificationCenter.DefaultCenter;
        _activeObserver ??= center.AddObserver(new NSString("NSApplicationDidBecomeActiveNotification"),
            _ => KeepHidden("app became active"));
        _keyObserver ??= center.AddObserver(new NSString("NSWindowDidBecomeKeyNotification"), notification =>
        {
            if (_window is { } window && notification.Object is { } key && key.Handle == window.NSWindow())
                KeepHidden("card became key");
        });
        _resignObserver ??= center.AddObserver(new NSString("NSApplicationDidResignActiveNotification"), _ =>
        {
            if (IsShown) Deactivated?.Invoke(this, EventArgs.Empty);
        });
        _resizeObserver ??= center.AddObserver(new NSString("NSWindowDidResizeNotification"), notification =>
        {
            if (IsShown && _window is { } window && notification.Object is { } resized &&
                resized.Handle == window.NSWindow())
                Pin(resized.Handle);
        });
    }

    /// <summary>
    ///     Catalyst creates the NSWindow after the scene connects, so the first styling finds none: look again every
    ///     100 ms for 5 s, then style it and order it out unless the card is wanted (a start with --show).
    /// </summary>
    private void SearchPanel(Window window)
    {
        if (_searchingPanel) return;

        _searchingPanel = true;
        var attempts = 0;
        window.Dispatcher.StartTimer(PanelSearchInterval, () =>
        {
            attempts++;
            var panel = window.NSWindow();
            if (panel == IntPtr.Zero)
            {
                if (attempts < PanelSearchAttempts) return true;

                logger.LogError("card: no NSWindow after {Waited:0} ms; the system's title bar and place stay",
                    attempts * PanelSearchInterval.TotalMilliseconds);
                _searchingPanel = false;
                return false;
            }

            logger.LogInformation("card: NSWindow found after {Waited:0} ms ({Class})",
                attempts * PanelSearchInterval.TotalMilliseconds, ClassName(panel));
            CardPanel.Style(panel);
            if (IsShown)
            {
                Place(window, _size);
                ShowPanel(panel);
            }
            else
            {
                CardPanel.Hide(panel);
            }

            _searchingPanel = false;
            return false;
        });
    }
}
