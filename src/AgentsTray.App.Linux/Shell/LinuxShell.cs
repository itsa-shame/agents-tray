using System.Net.Sockets;
using System.Runtime.CompilerServices;
using AgentsTray.App.Linux.Card;
using AgentsTray.App.Linux.Interop;
using AgentsTray.App.Linux.Panels;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.StatusNotifier;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;
using Gtk;
using Microsoft.Extensions.Logging;
using Tmds.DBus.Protocol;
using Application = Microsoft.Maui.Controls.Application;
using Constants = Gdk.Constants;
using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Shell;

/// <summary>
///     Linux (GTK4): a StatusNotifierItem tray icon with a DBusMenu, the card as an undecorated GTK
///     window. On X11 (GNOME runs the app on XWayland, see <see cref="LinuxPlacement.PrefersX11" />) the card
///     asks for its place under the clicked icon; on Wayland the compositor places windows, so the card goes
///     where it puts a new window (README: a Hyprland rule floats it next to the bar). Focusing a session's
///     terminal works under Hyprland (hyprctl).
/// </summary>
public sealed class LinuxShell : IPlatformShell
{
    private const int TrayPixels = 32;

    /// <summary>Between the panel and the card, and the least distance to the work area's edges (logical pixels).</summary>
    private const double CardGap = 8;

    private const double CardMargin = 8;

    /// <summary>How long a show may wait for Mutter to take the card on (<see cref="X11Windows.WaitUntilManaged" />).</summary>
    private static readonly TimeSpan ManageWait = TimeSpan.FromMilliseconds(200);

    private readonly CardSurfaceLayout _cardLayout = new();
    private readonly ConditionalWeakTable<Window, object> _escapeHooked = [];
    private readonly StatusNotifierItem _item;
    private readonly ILogger<LinuxShell> _logger;

    private readonly ILoggerFactory _loggers;
    private readonly DBusMenu _menu;
    private readonly PanelFrameStyle _panelFrame = new();
    private readonly PanelSurfaceLayout _panelLayout;

    /// <summary>The last click on the tray icon the panel reported; the icon stays put, so later shows use it too.</summary>
    private (double X, double Y)? _lastClick;

    private TaskCompletionSource? _menuRequest;
    private bool _themeHooked;

    public LinuxShell(ILoggerFactory loggers)
    {
        _loggers = loggers;
        _logger = loggers.CreateLogger<LinuxShell>();
        _panelLayout = new PanelSurfaceLayout(loggers.CreateLogger<PanelSurfaceLayout>());
        _menu = new DBusMenu(OnUiThreadAsync, RequestMenuAsync, loggers.CreateLogger<DBusMenu>());
        _item = new StatusNotifierItem(loggers.CreateLogger<StatusNotifierItem>(), _menu);
        _item.Activated += (_, click) => _ = OnUiThreadAsync(() => Activate(click));
        // A host without dbusmenu asks for a context menu, which only the panel could draw: open the card instead.
        _item.ContextMenuRequested += (_, click) => _ = OnUiThreadAsync(() => Activate(click));
    }

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;

    /// <summary>Not raised: the card closes when it loses focus or the icon is clicked again.</summary>
    public event EventHandler? CardDismissed
    {
        add { }
        remove { }
    }

    /// <summary>Esc in a panel window (the history, the settings).</summary>
    public event EventHandler<Microsoft.Maui.Controls.Window>? PanelWindowDismissed;

    /// <summary>Not raised: Wayland has no global shortcuts; the compositor binds `agents-tray --show` instead.</summary>
    public event EventHandler<HotkeyAction>? HotkeyPressed
    {
        add { }
        remove { }
    }

    /// <summary>
    ///     The history and the settings need more room than the card: windows of their own, which GNOME centres on the screen
    ///     (the card's surface layout does not reach them, <see cref="PanelSurfaceLayout" /> does).
    /// </summary>
    public bool HistoryInWindow => true;

    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => false;

    public bool TrayMenuOpensCard => true;

    public HostOs Os => HostOs.Linux;

    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-tray-cli");

    public TrayIconFormat TrayIconFormat => new(TrayPixels, false);

    public ThemeInfo ReadTheme()
    {
        if (!_themeHooked && Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
            _themeHooked = true;
        }

        var light = Application.Current?.RequestedTheme == AppTheme.Light;
        var lightPanel = LinuxPanels.IsLight(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"), light);
        return new ThemeInfo(light, false, null, lightPanel);
    }

    public void StartTray()
    {
        if (Application.Current?.Windows.FirstOrDefault() is { } window && Native(window) is { } native)
            _logger.LogInformation("display: {Display}",
                X11Windows.IsX11(native)
                    ? "X11, the card goes under the tray icon"
                    : "Wayland, the compositor places the card");

        _ = StartTrayAsync();
    }

    public void UpdateTray(IconBitmap icon, string tooltip)
    {
        _item.Update(icon, tooltip);
    }

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        _menu.Update(menu);
        _menuRequest?.TrySetResult();
    }

    public void StyleCard(Microsoft.Maui.Controls.Window window, ThemeColors colors)
    {
        if (Native(window) is { } native)
        {
            native.SetDecorated(false);
            native.SetResizable(false);
            native.SetTitle("Agents");
        }
    }

    public double MaxCardHeight(Microsoft.Maui.Controls.Window window)
    {
        if (Native(window) is { } native && X11Windows.IsX11(native) &&
            X11Windows.WorkArea(native, _lastClick) is { } area) return area.Height - CardGap - CardMargin;

        var display = DeviceDisplayHeight();
        return display > 0 ? display - 96 : 900;
    }

    /// <summary>
    ///     X11: the side <see cref="PlaceCard" /> puts the card on (the clicked icon's half of the work area); else
    ///     downward.
    /// </summary>
    public CardDirection CardDirectionFor(Microsoft.Maui.Controls.Window window)
    {
        var area = Native(window) is { } native && X11Windows.IsX11(native)
            ? X11Windows.WorkArea(native, _lastClick)
            : null;
        return LinuxPlacement.Direction(area, _lastClick);
    }

    /// <summary>The undecorated GTK window takes clicks over its whole surface.</summary>
    public bool CaptionFixedOnTop => false;

    public void ShowCard(Microsoft.Maui.Controls.Window window, Size size)
    {
        ResizeCard(window, size);
        if (Native(window) is not { } native) return;

        // Opened from the tray: the panel's activation token lets the compositor give the card the focus.
        if (_item.TakeActivationToken() is { Length: > 0 } token) native.SetStartupId(token);

        if (!X11Windows.IsX11(native))
        {
            native.Present();
            return;
        }

        native.Realize();
        PlaceCard(native, size, true);
        native.Present();
        // Mutter may have centred it after all (GTK's idle rewrites the hints right after the map): move it again once
        // Mutter has it, before GTK draws its first frame.
        var managed = X11Windows.WaitUntilManaged(native, ManageWait, out var waited);
        PlaceCard(native, size, false);
        if (!managed)
            _logger.LogInformation("card: the window manager had not taken the card on after {Waited:0} ms",
                waited.TotalMilliseconds);
    }

    /// <summary>
    ///     The surface carries the size (CardSurfaceLayout); the card measures what is inside the surface
    ///     (CardPage.DesiredHeight), so this request never feeds back into the next one.
    /// </summary>
    public void ResizeCard(Microsoft.Maui.Controls.Window window, Size size)
    {
        _cardLayout.Resize(window, size);
        window.Width = size.Width;
        window.Height = size.Height;
        // Above a bottom panel the card's top moves with its height.
        if (Native(window) is { } native && native.GetVisible() && X11Windows.IsX11(native))
            PlaceCard(native, size, false);
    }

    public void HideCard(Microsoft.Maui.Controls.Window window)
    {
        Native(window)?.SetVisible(false);
    }

    public void ShowCardForCapture(Microsoft.Maui.Controls.Window window, Size size)
    {
        ShowCard(window, size);
    }

    public bool FocusSession(int pid)
    {
        return Environment.GetEnvironmentVariable(LinuxSessionFocus.HyprlandVariable) is { Length: > 0 }
               && LinuxSessionFocus.Focus(pid, new ProcessCommandRunner(), LinuxSessionFocus.ReadParent);
    }

    public Task<string?> PickFolderAsync(Microsoft.Maui.Controls.Window window, string initialFolder)
    {
        return LinuxFolderPicker.PickAsync(Native(window), initialFolder,
            _loggers.CreateLogger(typeof(LinuxFolderPicker)));
    }

    /// <summary>
    ///     The size goes on the MAUI window before it is opened: the backend maps it to the GTK default size before it shows
    ///     the window, so the compositor places the window (GNOME: centred) at that size. The size is also the minimum, as
    ///     on macOS.
    /// </summary>
    public void PreparePanelWindow(Microsoft.Maui.Controls.Window window, Size size)
    {
        window.Width = size.Width;
        window.Height = size.Height;
        window.MinimumWidth = size.Width;
        window.MinimumHeight = size.Height;
    }

    /// <summary>
    ///     A frame like GNOME's own apps (<see cref="PanelFrameStyle" />: title, window buttons, rounded corners) whose Esc
    ///     goes
    ///     to the controller; its content is laid out again after changes inside it (<see cref="PanelSurfaceLayout" />).
    /// </summary>
    public void StylePanelWindow(Microsoft.Maui.Controls.Window window, ThemeColors colors)
    {
        _panelLayout.Watch(window);
        if (Native(window) is not { } native) return;

        native.SetDecorated(true);
        native.SetResizable(true);
        native.SetTitle(window.Title ?? "");
        _panelFrame.Apply(native, colors);
        if (_escapeHooked.TryGetValue(native, out _)) return;

        var keys = EventControllerKey.New();
        keys.OnKeyPressed += (_, e) =>
        {
            if (e.Keyval != Constants.KEY_Escape) return false;

            PanelWindowDismissed?.Invoke(this, window);
            return true;
        };
        native.AddController(keys);
        _escapeHooked.Add(native, keys);
    }

    /// <summary>Brings the window forward; Wayland gives no way to move it, the compositor placed it when it opened.</summary>
    public void ShowPanelWindow(Microsoft.Maui.Controls.Window window, Size size)
    {
        if (Native(window) is { } native) native.Present();
    }

    public void ShowPanelWindowForCapture(Microsoft.Maui.Controls.Window window, Size size)
    {
    }

    public void CloseWindow(Microsoft.Maui.Controls.Window window)
    {
        Application.Current?.CloseWindow(window);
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
        _item.Dispose();
    }

    /// <summary>
    ///     X11: the card's place under the clicked icon (<see cref="LinuxPlacement.TopLeft" />), asked for before it is
    ///     mapped.
    /// </summary>
    private void PlaceCard(Window native, Size size, bool log)
    {
        if (X11Windows.WorkArea(native, _lastClick) is not { } area) return;

        var (x, y) = LinuxPlacement.TopLeft(area, _lastClick, size.Width, size.Height, CardGap, CardMargin);
        X11Windows.Place(native, x, y);
        if (log)
            _logger.LogInformation(
                "card: placed at {X:0},{Y:0} (X11), work area {AreaX:0},{AreaY:0} {AreaWidth:0}x{AreaHeight:0}, click {Click}",
                x, y, area.X, area.Y, area.Width, area.Height, _lastClick is { } c ? $"{c.X:0},{c.Y:0}" : "unknown");
    }

    private void Activate(TrayClick click)
    {
        if (click.IsKnown) _lastClick = (click.X, click.Y);

        TrayActivated?.Invoke(this, EventArgs.Empty);
    }

    private static Window? Native(Microsoft.Maui.Controls.Window window)
    {
        return window.Handler?.PlatformView as Window;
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

    private async Task StartTrayAsync()
    {
        if (DBusAddress.Session is not { Length: > 0 } address)
        {
            _logger.LogError("tray: no D-Bus session bus (DBUS_SESSION_BUS_ADDRESS), so no tray icon");
            return;
        }

        try
        {
            await _item.StartAsync(address);
            await RequestMenuAsync();
        }
        catch (Exception error) when (error is DBusExceptionBase or InvalidOperationException or IOException
                                          or SocketException or ObjectDisposedException)
        {
            _logger.LogError(error, "tray: could not export the tray icon on the session bus");
        }
    }

    /// <summary>Asks the controller for a fresh menu (recent folders, language) before the panel shows it.</summary>
    private async Task RequestMenuAsync()
    {
        var request = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _menuRequest = request;
        await OnUiThreadAsync(() => TrayMenuRequested?.Invoke(this, EventArgs.Empty));
        await Task.WhenAny(request.Task, Task.Delay(TimeSpan.FromSeconds(1)));
    }

    private static Task OnUiThreadAsync(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            action();
            return Task.CompletedTask;
        }

        return dispatcher.DispatchAsync(action);
    }
}