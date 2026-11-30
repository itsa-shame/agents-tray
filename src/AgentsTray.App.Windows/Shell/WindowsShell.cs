using Windows.Graphics;
using Windows.Storage.Pickers;
using Windows.System;
using AgentsTray.App.WinUI.Card;
using AgentsTray.App.WinUI.Fixes;
using AgentsTray.App.WinUI.Sessions;
using AgentsTray.App.WinUI.Shortcuts;
using AgentsTray.App.WinUI.Theme;
using AgentsTray.App.WinUI.Tray;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;
using static AgentsTray.App.WinUI.Interop.NativeMethods;
using Application = Microsoft.Maui.Controls.Application;
using NativeWindow = Microsoft.UI.Xaml.Window;
using Window = Microsoft.Maui.Controls.Window;

namespace AgentsTray.App.WinUI.Shell;

/// <summary>
///     Windows: a Shell_NotifyIcon tray icon with a Win32 menu, and the card as a flyout in the
///     work-area corner next to the tray — no title bar, not in the taskbar or Alt+Tab, always on top,
///     rounded with the DWM shadow, Windows acrylic behind a veil (SurfaceFill) when transparency is on.
/// </summary>
public sealed class WindowsShell(ILoggerFactory loggers) : IPlatformShell
{
    private const int MarginDip = 12;
    private const int OffScreen = -20000;

    /// <summary>A panel window's title-bar icon in device-independent pixels.</summary>
    private const int PanelIconSize = 16;

    private const double DefaultDpi = 96;
    private readonly ILogger<WindowsShell> _logger = loggers.CreateLogger<WindowsShell>();
    private readonly ILoggerFactory _loggers = loggers;

    // Window icons (taskbar, Alt+Tab) by colour and pixel size: a window keeps using its HICON, so they live
    // until Dispose. The title bar's mark is MAUI's TitleBar (PanelTitleBars).
    private readonly Dictionary<(Rgba Mark, int Size), IntPtr> _panelIcons = [];

    private readonly HashSet<NativeWindow> _panelsHooked = [];
    private readonly HotkeyRecorder _recorder = new(loggers.CreateLogger<HotkeyRecorder>());
    private GlobalHotkeys? _hotkeys;
    private bool _keysHooked;
    private bool _lightApps;
    private bool _styled;
    private TrayIcon? _tray;

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;
    public event EventHandler? CardDismissed;
    public event EventHandler<Window>? PanelWindowDismissed;
    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public bool HistoryInWindow => true;

    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => true;

    /// <summary>A click on the icon opens the card; its menu comes on a right click.</summary>
    public bool TrayMenuOpensCard => false;

    public HostOs Os => HostOs.Windows;

    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-tray-cli.exe");

    public TrayIconFormat TrayIconFormat => new(ScreenGeometry.TrayIconSize(), false);

    public ThemeInfo ReadTheme()
    {
        var theme = WindowsTheme.Read();
        _lightApps = theme.LightApps;
        return theme;
    }

    public void StartTray()
    {
        _tray = new TrayIcon(_loggers.CreateLogger<TrayIcon>());
        _tray.Activated += (_, _) => TrayActivated?.Invoke(this, EventArgs.Empty);
        _tray.ContextMenuRequested += (_, _) => TrayMenuRequested?.Invoke(this, EventArgs.Empty);
        _tray.SystemThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
        _tray.HotkeyMessage += (_, id) =>
        {
            if (GlobalHotkeys.ActionOf(id) is { } action) HotkeyPressed?.Invoke(this, action);
        };
        _hotkeys = new GlobalHotkeys(_tray.Handle, _loggers.CreateLogger<GlobalHotkeys>());
    }

    public IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys)
    {
        return _hotkeys?.Register(hotkeys) ?? hotkeys.Assigned().Select(h => h.Action).ToList();
    }

    public Task<KeyChord?> RecordHotkeyAsync()
    {
        return _recorder.RecordAsync();
    }

    public void CancelHotkeyRecording()
    {
        _recorder.Cancel();
    }

    public void UpdateTray(IconBitmap icon, string tooltip)
    {
        _tray?.Update(icon, tooltip);
    }

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        if (_tray is not null) PopupMenu.Show(menu, _tray.Handle, _lightApps);
    }

    public void StyleCard(Window window, ThemeColors colors)
    {
        if (Native(window) is not { } native) return;

        var app = native.AppWindow;
        app.IsShownInSwitchers = false;
        if (app.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsAlwaysOnTop = true;
            presenter.SetBorderAndTitleBar(true, false);
        }

        if (!_styled)
        {
            // MAUI activates its first window right after this; off-screen it does not flash before the tray app hides it.
            app.Move(new PointInt32(OffScreen, OffScreen));
            _styled = true;
        }

        // MAUI draws its own title bar into an extended frame; without the extension and without the
        // presenter's title bar there is none at all. AppWindow's extended title bar still keeps the
        // top 32 px as the caption, so the card puts only its title strip there (AGENTS.md, Traps).
        native.ExtendsContentIntoTitleBar = false;
        native.SystemBackdrop = colors.UseAcrylic ? new DesktopAcrylicBackdrop() : null;
        var hwnd = WindowNative.GetWindowHandle(native);
        NoMaximize.Apply(hwnd);
        SetDwm(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
        SetDwm(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);
        WindowRoot.MakeTransparent(native, colors.UseAcrylic);
        WindowRoot.HideMauiTitleBar(native);
        HookEscape(native);
    }

    public double MaxCardHeight(Window window)
    {
        var area = Area();
        return area.Work.Height / area.Scale - 2 * MarginDip;
    }

    /// <summary>
    ///     The same edge <see cref="ScreenGeometry.CardOrigin" /> puts the card at: a taskbar on the left or right keeps
    ///     its tray at the bottom.
    /// </summary>
    public CardDirection CardDirectionFor(Window window)
    {
        return Area().Edge == TaskbarEdge.Top ? CardDirection.Downward : CardDirection.Upward;
    }

    /// <summary>Windows App SDK keeps its non-client input sink over the top 32 px of the client (AGENTS.md, Traps).</summary>
    public bool CaptionFixedOnTop => true;

    public void ShowCard(Window window, Size size)
    {
        if (Native(window) is not { } native) return;

        Place(native, size);
        WindowRoot.HideMauiTitleBar(native);
        native.AppWindow.Show(true);
        native.Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(native));
    }

    public void ResizeCard(Window window, Size size)
    {
        if (Native(window) is { } native)
        {
            Place(native, size);
            WindowRoot.HideMauiTitleBar(native);
        }
    }

    public void HideCard(Window window)
    {
        Native(window)?.AppWindow.Hide();
    }

    public void ShowCardForCapture(Window window, Size size)
    {
        if (Native(window) is not { } native) return;

        var app = native.AppWindow;
        ResizeClientExactly(app, new SizeInt32((int)Math.Round(size.Width), (int)Math.Round(size.Height)));
        app.Move(new PointInt32(OffScreen, OffScreen));
        app.Show(false);
    }

    public bool FocusSession(int pid)
    {
        return TerminalFocus.Focus(pid);
    }

    public async Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        if (Native(window) is not { } native) return null;

        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(native));
        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        if (Native(window) is not { } native) return;

        if (native.AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMinimizable = false;
            presenter.IsMaximizable = false;
        }

        var hwnd = WindowNative.GetWindowHandle(native);
        NoMaximize.Apply(hwnd);
        SetDwm(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
        SetPanelIcon(native, hwnd, colors);
        HookPanelEscape(native, window);
    }

    /// <summary>Sizes the window (DIPs × monitor scale) and centres it in the work area of the tray's monitor.</summary>
    public void ShowPanelWindow(Window window, Size size)
    {
        if (Native(window) is not { } native) return;

        var area = Area();
        var app = native.AppWindow;
        app.Resize(new SizeInt32((int)Math.Round(size.Width * area.Scale), (int)Math.Round(size.Height * area.Scale)));
        var outer = app.Size;
        app.Move(new PointInt32(area.Work.Left + (area.Work.Width - outer.Width) / 2,
            area.Work.Top + (area.Work.Height - outer.Height) / 2));
        app.Show(true);
        native.Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(native));
    }

    public void ShowPanelWindowForCapture(Window window, Size size)
    {
        if (Native(window) is not { } native) return;

        var app = native.AppWindow;
        app.ResizeClient(new SizeInt32((int)Math.Round(size.Width), (int)Math.Round(size.Height)));
        app.Move(new PointInt32(OffScreen, OffScreen));
        app.Show(false);
    }

    public void CloseWindow(Window window)
    {
        Application.Current?.CloseWindow(window);
    }

    /// <summary>Nothing before opening: <see cref="ShowPanelWindow" /> sizes and centres the window once it exists.</summary>
    public void PreparePanelWindow(Window window, Size size)
    {
    }

    public void Dispose()
    {
        _recorder.Dispose();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _tray?.Dispose();
        _tray = null;
        foreach (var icon in _panelIcons.Values) DestroyIcon(icon);

        _panelIcons.Clear();
    }

    /// <summary>The window's icon (taskbar, Alt+Tab): the robot mark in the accent text colour, as in the card's title strip.</summary>
    private void SetPanelIcon(NativeWindow native, IntPtr hwnd, ThemeColors colors)
    {
        var dpi = GetDpiForWindow(hwnd);
        var size = (int)Math.Round(PanelIconSize * (dpi > 0 ? dpi : DefaultDpi) / DefaultDpi);
        var key = (colors.AccentText, size);
        if (!_panelIcons.TryGetValue(key, out var icon))
        {
            var bitmap = TrayIconRaster.Render(new TrayIconState(size, 0, 0, colors.IsLight, colors.AccentBase,
                Mark: colors.AccentText));
            try
            {
                icon = TrayIcon.CreateIcon(bitmap);
            }
            catch (InvalidOperationException error)
            {
                _logger.LogError(error, "panel window: could not create the title-bar icon");
                return;
            }

            _panelIcons[key] = icon;
        }

        native.AppWindow.SetIcon(Win32Interop.GetIconIdFromIcon(icon));
    }

    private static NativeWindow? Native(Window window)
    {
        return window.Handler?.PlatformView as NativeWindow;
    }

    private static void SetDwm(IntPtr hwnd, int attribute, int value)
    {
        DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
    }

    private MonitorArea Area()
    {
        return ScreenGeometry.MonitorAround(_tray?.IconRect() ?? ScreenGeometry.TaskbarRect());
    }

    /// <summary>Sizes the client area (DIPs × monitor scale) and puts the window in the corner next to the tray.</summary>
    private void Place(NativeWindow native, Size size)
    {
        var area = Area();
        var app = native.AppWindow;
        ResizeClientExactly(app,
            new SizeInt32((int)Math.Round(size.Width * area.Scale), (int)Math.Round(size.Height * area.Scale)));
        var outer = app.Size;
        var (x, y) =
            ScreenGeometry.CardOrigin(area, outer.Width, outer.Height, (int)Math.Round(MarginDip * area.Scale));
        app.Move(new PointInt32(x, y));
    }

    /// <summary>Without a title bar AppWindow still adds the caption height to the client; it is measured and taken back off.</summary>
    private static void ResizeClientExactly(AppWindow app, SizeInt32 client)
    {
        if (app.ClientSize == client) return;

        app.ResizeClient(client);
        var extra = app.ClientSize.Height - client.Height;
        if (extra != 0) app.ResizeClient(new SizeInt32(client.Width, client.Height - extra));
    }

    /// <summary>Esc in a panel window asks to close it; each window is hooked once.</summary>
    private void HookPanelEscape(NativeWindow native, Window window)
    {
        if (native.Content is not UIElement content || !_panelsHooked.Add(native)) return;

        content.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Escape)
            {
                PanelWindowDismissed?.Invoke(this, window);
                e.Handled = true;
            }
        };
        native.Closed += (_, _) => _panelsHooked.Remove(native);
    }

    private void HookEscape(NativeWindow native)
    {
        if (_keysHooked || native.Content is not UIElement content) return;

        content.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Escape)
            {
                CardDismissed?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        };
        _keysHooked = true;
    }
}