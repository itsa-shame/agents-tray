using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Platform.Card;
using AgentsToolkit.WinUI.Platform.Fixes;
using AgentsToolkit.WinUI.Platform.Interop;
using AgentsToolkit.WinUI.Platform.Tray;
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;
using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Panels;

/// <summary>
///     A panel window (history, settings): titled, without minimize or maximize, the robot mark as its icon, Mica behind
///     the content when transparency is on, centred in the work area of the tray's monitor. Esc asks to close it.
/// </summary>
internal sealed class PanelWindow : Window
{
    /// <summary>The title-bar icon in device-independent pixels.</summary>
    private const int IconSize = 16;

    private const double DefaultDpi = 96;

    private readonly IntPtr _hwnd;
    private readonly ILogger _logger;
    private readonly Func<MonitorArea> _trayArea;
    private IntPtr _icon;
    private bool? _mica;

    public PanelWindow(UIElement content, string title, Func<MonitorArea> trayArea, ILogger logger)
    {
        _trayArea = trayArea;
        _logger = logger;
        Title = title;
        Content = content;
        _hwnd = WindowNative.GetWindowHandle(this);
        var presenter = OverlappedPresenter.Create();
        presenter.IsMinimizable = false;
        presenter.IsMaximizable = false;
        AppWindow.SetPresenter(presenter);
        NoMaximize.Apply(_hwnd);
        content.KeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Escape) return;

            Dismissed?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        };
        Activated += (_, e) => IsActive = e.WindowActivationState != WindowActivationState.Deactivated;
        Closed += (_, _) =>
        {
            if (_icon != IntPtr.Zero) DestroyIcon(_icon);
            _icon = IntPtr.Zero;
        };
    }

    /// <summary>The window has the focus now (a dialog goes over it).</summary>
    public bool IsActive { get; private set; }

    /// <summary>Esc in the window.</summary>
    public event EventHandler? Dismissed;

    /// <summary>Theme: Mica or a solid frame, the caption's dark mode, the icon in the accent text colour.</summary>
    public void Style(ThemeColors colors)
    {
        if (_mica != colors.UseAcrylic)
        {
            SystemBackdrop = colors.UseAcrylic ? new MicaBackdrop() : null;
            _mica = colors.UseAcrylic;
        }

        PlatformWindows.SetDwm(_hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
        SetIcon(colors);
    }

    /// <summary>
    ///     Sizes the window (DIPs × monitor scale), no bigger than the work area of the tray's monitor (a laptop at 150 %
    ///     leaves 672 DIPs over the taskbar, and the buttons are at the bottom), centres it there, brings it forward.
    /// </summary>
    public void Show(Size size)
    {
        var area = _trayArea();
        var app = AppWindow;
        app.Resize(new SizeInt32(Math.Min((int)Math.Round(size.Width * area.Scale), area.Work.Width),
            Math.Min((int)Math.Round(size.Height * area.Scale), area.Work.Height)));
        var outer = app.Size;
        app.Move(new PointInt32(area.Work.Left + (area.Work.Width - outer.Width) / 2,
            area.Work.Top + (area.Work.Height - outer.Height) / 2));
        BringForward();
    }

    /// <summary>Forward again without moving (it is open already).</summary>
    public void BringForward()
    {
        AppWindow.Show(true);
        Activate();
        SetForegroundWindow(_hwnd);
    }

    /// <summary>Shown off-screen without taking the focus, for --screenshots.</summary>
    public void ShowForCapture(Size size)
    {
        var app = AppWindow;
        var scale = _trayArea().Scale;
        app.ResizeClient(new SizeInt32((int)Math.Round(size.Width * scale), (int)Math.Round(size.Height * scale)));
        app.Move(new PointInt32(ScreenGeometry.OffScreen, ScreenGeometry.OffScreen));
        app.Show(false);
    }

    /// <summary>The window's icon (title bar, taskbar, Alt+Tab): the robot mark in the accent text colour.</summary>
    private void SetIcon(ThemeColors colors)
    {
        var dpi = GetDpiForWindow(_hwnd);
        var size = (int)Math.Round(IconSize * (dpi > 0 ? dpi : DefaultDpi) / DefaultDpi);
        var bitmap = TrayIconRaster.Render(new TrayIconState(size, 0, 0, colors.IsLight, colors.AccentBase,
            Mark: colors.AccentText));
        IntPtr icon;
        try
        {
            icon = TrayIcon.CreateIcon(bitmap);
        }
        catch (InvalidOperationException error)
        {
            _logger.LogError(error, "panel window: could not create the title-bar icon");
            return;
        }

        AppWindow.SetIcon(Win32Interop.GetIconIdFromIcon(icon));
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
        _icon = icon;
    }
}
