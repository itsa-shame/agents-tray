using AgentsTray.App.WinUI.Fixes;
using AgentsTray.App.WinUI.Interop;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Design;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;
using Windows.Graphics;
using Windows.System;

using static AgentsTray.App.WinUI.Interop.NativeMethods;
using NativeWindow = Microsoft.UI.Xaml.Window;
using Window = Microsoft.Maui.Controls.Window;

namespace AgentsTray.App.WinUI.Card;

/// <summary>
///     The card as a flyout in the work-area corner next to the tray: no title bar, not in the taskbar or Alt+Tab, always
///     on top, rounded with the DWM shadow, Windows acrylic behind a veil (SurfaceFill) when transparency is on.
///     <paramref name="trayArea" /> is the monitor around the tray icon, asked for at every placement.
/// </summary>
internal sealed class CardWindow(Func<MonitorArea> trayArea)
{
    private const int MarginDip = 12;
    private bool _keysHooked;
    private bool _styled;

    /// <summary>Esc in the card.</summary>
    public event EventHandler? Dismissed;

    public void Style(Window window, ThemeColors colors)
    {
        if (window.Native() is not { } native) return;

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
            app.Move(new PointInt32(ScreenGeometry.OffScreen, ScreenGeometry.OffScreen));
            _styled = true;
        }

        // MAUI draws its own title bar into an extended frame; without the extension and without the
        // presenter's title bar there is none at all. AppWindow's extended title bar still keeps the
        // top 32 px as the caption, so the card puts only its title strip there (AGENTS.md, Traps).
        native.ExtendsContentIntoTitleBar = false;
        native.SystemBackdrop = colors.UseAcrylic ? new DesktopAcrylicBackdrop() : null;
        var hwnd = WindowNative.GetWindowHandle(native);
        NoMaximize.Apply(hwnd);
        PlatformWindows.SetDwm(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
        PlatformWindows.SetDwm(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);
        WindowRoot.MakeTransparent(native, colors.UseAcrylic);
        WindowRoot.HideMauiTitleBar(native);
        HookEscape(native);
    }

    public double MaxHeight()
    {
        var area = trayArea();
        return area.Work.Height / area.Scale - 2 * MarginDip;
    }

    /// <summary>
    ///     The same edge <see cref="ScreenGeometry.CardOrigin" /> puts the card at: a taskbar on the left or right keeps
    ///     its tray at the bottom.
    /// </summary>
    public CardDirection Direction()
    {
        return trayArea().Edge == TaskbarEdge.Top ? CardDirection.Downward : CardDirection.Upward;
    }

    public void Show(Window window, Size size)
    {
        if (window.Native() is not { } native) return;

        Place(native, size);
        WindowRoot.HideMauiTitleBar(native);
        native.AppWindow.Show(true);
        native.Activate();
        SetForegroundWindow(WindowNative.GetWindowHandle(native));
    }

    public void Resize(Window window, Size size)
    {
        if (window.Native() is { } native)
        {
            Place(native, size);
            WindowRoot.HideMauiTitleBar(native);
        }
    }

    public void Hide(Window window)
    {
        window.Native()?.AppWindow.Hide();
    }

    public void ShowForCapture(Window window, Size size)
    {
        if (window.Native() is not { } native) return;

        var app = native.AppWindow;
        ResizeClientExactly(app, new SizeInt32((int)Math.Round(size.Width), (int)Math.Round(size.Height)));
        app.Move(new PointInt32(ScreenGeometry.OffScreen, ScreenGeometry.OffScreen));
        app.Show(false);
    }

    /// <summary>Sizes the client area (DIPs × monitor scale) and puts the window in the corner next to the tray.</summary>
    private void Place(NativeWindow native, Size size)
    {
        var area = trayArea();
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

    private void HookEscape(NativeWindow native)
    {
        if (_keysHooked || native.Content is not UIElement content) return;

        content.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Escape)
            {
                Dismissed?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        };
        _keysHooked = true;
    }
}
