using Windows.Graphics;
using Windows.System;
using AgentsTray.App.WinUI.Card;
using AgentsTray.App.WinUI.Fixes;
using AgentsTray.App.WinUI.Interop;
using AgentsTray.App.WinUI.Tray;
using AgentsTray.Core.Design;
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using WinRT.Interop;
using static AgentsTray.App.WinUI.Interop.NativeMethods;
using NativeWindow = Microsoft.UI.Xaml.Window;
using Window = Microsoft.Maui.Controls.Window;

namespace AgentsTray.App.WinUI.Panels;

/// <summary>
///     The panel windows (history, settings): titled windows without minimize or maximize, with the robot mark as their
///     icon, centred in the work area of the tray's monitor (<paramref name="trayArea" />); Esc asks to close them.
/// </summary>
internal sealed class PanelWindows(Func<MonitorArea> trayArea, ILogger<PanelWindows> logger) : IDisposable
{
    /// <summary>A panel window's title-bar icon in device-independent pixels.</summary>
    private const int IconSize = 16;

    private const double DefaultDpi = 96;

    private readonly HashSet<NativeWindow> _hooked = [];

    // Window icons (taskbar, Alt+Tab) by colour and pixel size: a window keeps using its HICON, so they live
    // until Dispose. The title bar's mark is MAUI's TitleBar (PanelTitleBars).
    private readonly Dictionary<(Rgba Mark, int Size), IntPtr> _icons = [];

    public void Dispose()
    {
        foreach (var icon in _icons.Values) DestroyIcon(icon);

        _icons.Clear();
    }

    /// <summary>Esc in a panel window; the argument is that window.</summary>
    public event EventHandler<Window>? Dismissed;

    public void Style(Window window, ThemeColors colors)
    {
        if (window.Native() is not { } native) return;

        if (native.AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMinimizable = false;
            presenter.IsMaximizable = false;
        }

        var hwnd = WindowNative.GetWindowHandle(native);
        NoMaximize.Apply(hwnd);
        PlatformWindows.SetDwm(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
        SetIcon(native, hwnd, colors);
        HookEscape(native, window);
    }

    /// <summary>Sizes the window (DIPs × monitor scale) and centres it in the work area of the tray's monitor.</summary>
    public void Show(Window window, Size size)
    {
        if (window.Native() is not { } native) return;

        var area = trayArea();
        var app = native.AppWindow;
        app.Resize(new SizeInt32((int)Math.Round(size.Width * area.Scale), (int)Math.Round(size.Height * area.Scale)));
        var outer = app.Size;
        app.Move(new PointInt32(area.Work.Left + (area.Work.Width - outer.Width) / 2,
            area.Work.Top + (area.Work.Height - outer.Height) / 2));
        app.Show(true);
        native.Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(native));
    }

    public void ShowForCapture(Window window, Size size)
    {
        if (window.Native() is not { } native) return;

        var app = native.AppWindow;
        app.ResizeClient(new SizeInt32((int)Math.Round(size.Width), (int)Math.Round(size.Height)));
        app.Move(new PointInt32(ScreenGeometry.OffScreen, ScreenGeometry.OffScreen));
        app.Show(false);
    }

    /// <summary>The window's icon (taskbar, Alt+Tab): the robot mark in the accent text colour, as in the card's title strip.</summary>
    private void SetIcon(NativeWindow native, IntPtr hwnd, ThemeColors colors)
    {
        var dpi = GetDpiForWindow(hwnd);
        var size = (int)Math.Round(IconSize * (dpi > 0 ? dpi : DefaultDpi) / DefaultDpi);
        var key = (colors.AccentText, size);
        if (!_icons.TryGetValue(key, out var icon))
        {
            var bitmap = TrayIconRaster.Render(new TrayIconState(size, 0, 0, colors.IsLight, colors.AccentBase,
                Mark: colors.AccentText));
            try
            {
                icon = TrayIcon.CreateIcon(bitmap);
            }
            catch (InvalidOperationException error)
            {
                logger.LogError(error, "panel window: could not create the title-bar icon");
                return;
            }

            _icons[key] = icon;
        }

        native.AppWindow.SetIcon(Win32Interop.GetIconIdFromIcon(icon));
    }

    /// <summary>Esc in a panel window asks to close it; each window is hooked once.</summary>
    private void HookEscape(NativeWindow native, Window window)
    {
        if (native.Content is not UIElement content || !_hooked.Add(native)) return;

        content.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Escape)
            {
                Dismissed?.Invoke(this, window);
                e.Handled = true;
            }
        };
        native.Closed += (_, _) => _hooked.Remove(native);
    }
}
