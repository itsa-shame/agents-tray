using AgentsTray.App.Mac.Card;
using AgentsTray.App.Mac.Panels;
using AgentsTray.App.Mac.Setup;
using AgentsTray.App.Mac.Theme;
using AgentsTray.App.Mac.Tray;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.Logging;
using UIKit;
using UniformTypeIdentifiers;
using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Shell;

/// <summary>
///     macOS (Mac Catalyst): a template icon in the menu bar with an NSMenu, and the card as a menu-bar panel under the
///     icon (<see cref="CardPanel" />): no title bar, ordered in on a click and out again on a second click, Esc or when
///     another app becomes active; a menu-bar app has no Dock icon. Focusing a session's tab goes through AppleScript
///     (Terminal.app, iTerm2).
/// </summary>
public sealed class MacShell(ILoggerFactory loggers) : IPlatformShell
{
    private const int TrayPixels = 36; // 18 pt at 2x
    private const double Gap = 6;
    private const double ScreenMargin = 8;
    private const int PanelSearchAttempts = 50;
    private static readonly TimeSpan PanelSearchInterval = TimeSpan.FromMilliseconds(100);
    private readonly ILogger<MacShell> _logger = loggers.CreateLogger<MacShell>();

    private readonly ILoggerFactory _loggers = loggers;
    private readonly PanelWindows _panels = new(loggers.CreateLogger<PanelWindows>());
    private NSObject? _activeObserver;
    private Window? _card;
    private bool _cardShown;
    private Size _cardSize;
    private NSObject? _closeObserver;
    private NSObject? _keyObserver;
    private bool _panelMissingLogged;
    private NSObject? _resignObserver;
    private NSObject? _resizeObserver;
    private bool _searchingPanel;
    private StatusItem? _status;
    private bool _themeHooked;

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;

    /// <summary>Esc while the card is shown (the app delegate's key command, <see cref="OnEscape" />).</summary>
    public event EventHandler? CardDismissed;

    /// <summary>Another app became active while the card was shown (NSApplicationDidResignActiveNotification).</summary>
    public event EventHandler? CardDeactivated;

    /// <summary>Esc while a panel window (settings, history) is the key window (<see cref="OnEscape" />).</summary>
    public event EventHandler<Window>? PanelWindowDismissed;

    /// <summary>A panel window's NSWindow is closing (close button, Cmd+W, performClose:): Catalyst gives MAUI no Destroying.</summary>
    public event EventHandler<Window>? PanelWindowClosed;

    /// <summary>Not raised: no global shortcuts here (Carbon hot keys are untested).</summary>
    public event EventHandler<HotkeyAction>? HotkeyPressed
    {
        add { }
        remove { }
    }

    /// <summary>The history opens in a window of its own, a Catalyst scene like the settings (<see cref="PanelWindows" />).</summary>
    public bool HistoryInWindow => true;

    /// <summary>The settings open in a window of their own, a second Catalyst scene (<see cref="PanelWindows" />).</summary>
    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => false;

    /// <summary>A click on the icon opens the card; its menu comes on a right click.</summary>
    public bool TrayMenuOpensCard => false;

    public HostOs Os => HostOs.MacOS;

    /// <summary>The copy of the bundle's helper the app installs at its start (<see cref="MacHelperSetup" />).</summary>
    public string CliPath => MacHelperSetup.InstalledPath(AppPaths.Default());

    public TrayIconFormat TrayIconFormat => new(TrayPixels, true);

    public ThemeInfo ReadTheme()
    {
        if (!_themeHooked && Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
            _themeHooked = true;
        }

        var light = Application.Current?.RequestedTheme != AppTheme.Dark;
        return new ThemeInfo(light, false, MacAccent.Read(_loggers.CreateLogger(typeof(MacAccent))), light);
    }

    /// <summary>The menu-bar icon, and the helper installed or updated beside it (a real start only, not a screenshot run).</summary>
    public void StartTray()
    {
        MacHelperSetup.Start(AppPaths.Default(), _loggers.CreateLogger(typeof(MacHelperSetup)));
        _status = new StatusItem();
        _status.Activated += (_, _) => TrayActivated?.Invoke(this, EventArgs.Empty);
        _status.MenuRequested += (_, _) => TrayMenuRequested?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateTray(IconBitmap icon, string tooltip)
    {
        _status?.Update(icon, tooltip);
    }

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        _status?.ShowMenu(menu);
    }

    /// <summary>
    ///     Called when the card window is created (and on theme changes): hides the scene's title bar, watches for the
    ///     app losing the focus and, once Catalyst has made the NSWindow, turns it into the panel and orders it out
    ///     unless the card was asked for meanwhile.
    /// </summary>
    public void StyleCard(Window window, ThemeColors colors)
    {
        _card = window;
        HideTitlebar(window);
        Observe();
        var panel = Panel(window);
        if (panel != IntPtr.Zero)
            CardPanel.Style(panel);
        else
            SearchPanel(window);
    }

    public double MaxCardHeight(Window window)
    {
        var visible = VisibleFrame();
        return MenuBarPlacement.MaxHeight(visible, _status?.IconFrame(), Gap, ScreenMargin, AppKitPerPoint(window));
    }

    /// <summary>The menu bar is always at the top of its screen, and the card hangs under the status item.</summary>
    public CardDirection CardDirectionFor(Window window)
    {
        return CardDirection.Downward;
    }

    /// <summary>The panel has no title bar and its top takes clicks like the rest.</summary>
    public bool CaptionFixedOnTop => false;

    public void ShowCard(Window window, Size size)
    {
        _cardShown = true;
        _cardSize = size;
        HideTitlebar(window);
        var panel = Panel(window);
        if (panel != IntPtr.Zero) CardPanel.Style(panel);

        Place(window, size);
        if (IsTrue(SharedApp, "isHidden")) Send(SharedApp, Sel("unhide:"), IntPtr.Zero);

        ActivateApp();
        if (panel == IntPtr.Zero)
        {
            _logger.LogInformation("card: shown with the app; its NSWindow is not there yet");
            return;
        }

        ShowPanel(panel);
    }

    public void ResizeCard(Window window, Size size)
    {
        _cardSize = size;
        Place(window, size);
    }

    /// <summary>
    ///     Orders the card out; when the app is still the active one (a click on the icon, Esc), hides the app too, so
    ///     the focus goes back to the app that had it.
    /// </summary>
    public void HideCard(Window window)
    {
        _cardShown = false;
        var panel = Panel(window);
        if (panel != IntPtr.Zero) CardPanel.Hide(panel);

        // Hiding the app would take an open panel window (settings, history) along; the focus stays with that window instead.
        if (!_panels.AnyOpen && (panel == IntPtr.Zero || IsTrue(SharedApp, "isActive")))
            Send(SharedApp, Sel("hide:"), IntPtr.Zero);
    }

    public void ShowCardForCapture(Window window, Size size)
    {
        ShowCard(window, size);
    }

    public bool FocusSession(int pid)
    {
        return MacSessionFocus.Focus(pid, new ProcessCommandRunner(), Directory.Exists);
    }

    public Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        var root = (window.Handler?.PlatformView as UIWindow)?.RootViewController;
        if (root is null) return Task.FromResult<string?>(null);

        var result = new TaskCompletionSource<string?>();
        var picker = new UIDocumentPickerViewController([UTTypes.Folder], false)
        {
            DirectoryUrl = NSUrl.FromFilename(initialFolder)
        };
        picker.DidPickDocumentAtUrls += (_, e) => result.TrySetResult(e.Urls.FirstOrDefault()?.Path);
        picker.WasCancelled += (_, _) => result.TrySetResult(null);
        root.PresentViewController(picker, true, null);
        return result.Task;
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        _panels.Track(window);
    }

    /// <summary>Shows the panel window, and keeps the card out of sight once it is in front (<see cref="KeepCardHidden" />).</summary>
    public void ShowPanelWindow(Window window, Size size)
    {
        _panels.Show(window, size, () => KeepCardHidden("panel window shown"));
    }

    /// <summary>The same as <see cref="ShowPanelWindow" />: Catalyst has no off-screen window to capture (like the card).</summary>
    public void ShowPanelWindowForCapture(Window window, Size size)
    {
        _panels.Show(window, size);
    }

    public void CloseWindow(Window window)
    {
        _panels.Close(window);
    }

    /// <summary>Nothing before opening: <see cref="ShowPanelWindow" /> sizes and centres the window once Catalyst made it.</summary>
    public void PreparePanelWindow(Window window, Size size)
    {
    }

    public IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys)
    {
        return [];
    }

    public Task<KeyChord?> RecordHotkeyAsync()
    {
        return Task.FromResult<KeyChord?>(null);
    }

    public void CancelHotkeyRecording()
    {
    }

    public void Dispose()
    {
        foreach (var observer in new[]
                     { _resignObserver, _resizeObserver, _activeObserver, _keyObserver, _closeObserver })
            if (observer is not null)
                NSNotificationCenter.DefaultCenter.RemoveObserver(observer);

        _resignObserver = null;
        _resizeObserver = null;
        _activeObserver = null;
        _keyObserver = null;
        _closeObserver = null;
        _status?.Dispose();
        _status = null;
    }

    /// <summary>
    ///     Orders the panel in and logs where it landed: from <see cref="ShowCard" />, and once the NSWindow is found
    ///     after a start with --show.
    /// </summary>
    private void ShowPanel(IntPtr panel)
    {
        CardPanel.Show(panel);
        var frame = CardPanel.Frame(panel);
        var state =
            $"visible {CardPanel.IsVisible(panel)}, key {CardPanel.IsKey(panel)}, app active {IsTrue(SharedApp, "isActive")}";
        if (CardPanel.IsVisible(panel))
            _logger.LogInformation("card: shown at {X:0},{Top:0} (AppKit, top left) {Width:0}×{Height:0}, {State}",
                frame.X, frame.Top, frame.Width, frame.Height, state);
        else
            _logger.LogError("card: ordered in but not on screen ({State})", state);
    }

    /// <summary>
    ///     Esc reached the app delegate: in a panel window (the key window) it goes to that window (settings: a select's list,
    ///     an edit, then the window closes; history: an open menu, then the window closes); in the card it closes its
    ///     innermost
    ///     panel or hides it (the controller decides).
    /// </summary>
    internal void OnEscape()
    {
        if (_panels.Owning(Send(SharedApp, Sel("keyWindow"))) is { } panelWindow)
            PanelWindowDismissed?.Invoke(this, panelWindow);
        else if (_cardShown) CardDismissed?.Invoke(this, EventArgs.Empty);
    }

    private static UIWindow? UIWindowOf(Window window)
    {
        return window.Handler?.PlatformView as UIWindow;
    }

    private static UIWindowScene? Scene(Window window)
    {
        return UIWindowOf(window)?.WindowScene;
    }

    private static IntPtr Panel(Window window)
    {
        return UIWindowOf(window) is { } uiWindow ? CardPanel.Find(uiWindow) : IntPtr.Zero;
    }

    /// <summary>
    ///     The scene's own title bar off (Catalyst then draws the content up to the window's top edge). Applied again before
    ///     every show: MAUI's window controller sets the title visible when it is created.
    /// </summary>
    private static void HideTitlebar(Window window)
    {
        if (Scene(window)?.Titlebar is { } titlebar)
        {
            titlebar.TitleVisibility = UITitlebarTitleVisibility.Hidden;
            titlebar.Toolbar = null;
        }
    }

    /// <summary>The visible frame of the screen with the icon's menu bar, else of the main screen.</summary>
    private ScreenRect VisibleFrame()
    {
        return _status?.VisibleFrame() ?? ScreenRectOf(Send(Class("NSScreen"), Sel("mainScreen")), "visibleFrame");
    }

    /// <summary>AppKit points per card point: the iPad idiom draws the card at 77 %.</summary>
    private static double AppKitPerPoint(Window window)
    {
        var panel = Panel(window);
        var appWidth = UIWindowOf(window)?.Bounds.Width ?? 0;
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
        if (Scene(window) is not { } scene) return;

        var wanted = new CGSize(size.Width, size.Height);
        Restrict(scene.SizeRestrictions, wanted);
        var origin = scene.EffectiveGeometry?.SystemFrame.Location ?? CGPoint.Empty;
        scene.RequestGeometryUpdate(new UIWindowSceneGeometryPreferencesMac(new CGRect(origin, wanted)), error =>
            _logger.LogError("card: geometry update refused: {Error}", error.LocalizedDescription));

        var panel = Panel(window);
        if (panel != IntPtr.Zero)
        {
            Pin(panel);
        }
        else if (!_panelMissingLogged)
        {
            _panelMissingLogged = true;
            _logger.LogInformation("card: no NSWindow yet, left where the system put it");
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
        var (x, top) = MenuBarPlacement.TopLeft(VisibleFrame(), _status?.IconFrame(), frame.Width, Gap, ScreenMargin);
        if (Math.Abs(frame.X - x) > 0.5 || Math.Abs(frame.Top - top) > 0.5) CardPanel.MoveTopLeft(panel, x, top);
    }

    /// <summary>
    ///     Hides the card when another app becomes active, keeps it under the icon whenever it resizes, and keeps a hidden
    ///     card
    ///     hidden when the app becomes active or the card's window key on its own (<see cref="KeepCardHidden" />).
    /// </summary>
    private void Observe()
    {
        var center = NSNotificationCenter.DefaultCenter;
        _activeObserver ??= center.AddObserver(new NSString("NSApplicationDidBecomeActiveNotification"),
            _ => KeepCardHidden("app became active"));
        // The settings window closed by its close button or Cmd+W kept its draft and its MAUI window: no Destroying came.
        _closeObserver ??= center.AddObserver(new NSString("NSWindowWillCloseNotification"), notification =>
        {
            if (notification.Object is { } closing && _panels.Owning(closing.Handle) is { } panelWindow)
            {
                _logger.LogInformation("panel window: closed by the system");
                _panels.Forget(panelWindow);
                PanelWindowClosed?.Invoke(this, panelWindow);
            }
        });
        _keyObserver ??= center.AddObserver(new NSString("NSWindowDidBecomeKeyNotification"), notification =>
        {
            if (_card is { } card && notification.Object is { } window && window.Handle == Panel(card))
                KeepCardHidden("card became key");
        });
        _resignObserver ??= center.AddObserver(new NSString("NSApplicationDidResignActiveNotification"), _ =>
        {
            if (_cardShown) CardDeactivated?.Invoke(this, EventArgs.Empty);
        });
        _resizeObserver ??= center.AddObserver(new NSString("NSWindowDidResizeNotification"), notification =>
        {
            if (_cardShown && _card is { } card && notification.Object is { } resized && resized.Handle == Panel(card))
                Pin(resized.Handle);
        });
    }

    /// <summary>
    ///     Catalyst brings the card's window back by itself while the card should be hidden: a panel window opened again
    ///     left the card beside it (activating the app for that window, a scene restored). On the next turn of the UI loop, a
    ///     card that is on screen although not shown is ordered out again, and the reason logged.
    /// </summary>
    private void KeepCardHidden(string reason)
    {
        if (_cardShown || _card is not { } card) return;

        card.Dispatcher.Dispatch(() =>
        {
            var panel = Panel(card);
            if (!_cardShown && panel != IntPtr.Zero && IsTrue(panel, "isVisible"))
            {
                CardPanel.Hide(panel);
                _logger.LogInformation("card: on screen while hidden ({Reason}); ordered out again", reason);
            }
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
            var panel = Panel(window);
            if (panel == IntPtr.Zero)
            {
                if (attempts < PanelSearchAttempts) return true;

                _logger.LogError("card: no NSWindow after {Waited:0} ms; the system's title bar and place stay",
                    attempts * PanelSearchInterval.TotalMilliseconds);
                _searchingPanel = false;
                return false;
            }

            _logger.LogInformation("card: NSWindow found after {Waited:0} ms ({Class})",
                attempts * PanelSearchInterval.TotalMilliseconds, ClassName(panel));
            CardPanel.Style(panel);
            if (_cardShown)
            {
                Place(window, _cardSize);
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