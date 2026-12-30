using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Platform.Fixes;
using AgentsToolkit.WinUI.Platform.Interop;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;
using static AgentsToolkit.WinUI.Platform.Interop.NativeMethods;

namespace AgentsToolkit.WinUI.Platform.Card;

/// <summary>
///     The card as a flyout in the work-area corner next to the tray: no title bar, not in the taskbar or Alt+Tab, always
///     on top, rounded with the DWM shadow, Windows acrylic (<see cref="FlyoutAcrylic" />) behind a veil (SurfaceFill) when
///     transparency is on. Hidden,
///     never closed: closing it (Alt+F4) hides it like Esc.
/// </summary>
internal sealed class CardWindow : Window
{
    private const int MarginDip = 12;

    private readonly IntPtr _hwnd;
    private readonly Func<MonitorArea> _trayArea;
    private (bool Acrylic, bool Light)? _backdrop;

    public CardWindow(UIElement content, Func<MonitorArea> trayArea, string title)
    {
        _trayArea = trayArea;
        Title = title;
        Content = content;
        ExtendsContentIntoTitleBar = false;
        _hwnd = WindowNative.GetWindowHandle(this);

        var app = AppWindow;
        app.IsShownInSwitchers = false;
        // A presenter of its own: under NativeAOT a cast of AppWindow.Presenter to OverlappedPresenter fails quietly,
        // and the card kept its title bar.
        var presenter = OverlappedPresenter.Create();
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        presenter.SetBorderAndTitleBar(true, false);
        app.SetPresenter(presenter);

        app.Closing += (_, e) =>
        {
            e.Cancel = true;
            Dismissed?.Invoke(this, EventArgs.Empty);
        };
        NoMaximize.Apply(_hwnd);
        PlatformWindows.SetDwm(_hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);
        content.KeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Escape) return;

            Dismissed?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        };
        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated) Deactivated?.Invoke(this, EventArgs.Empty);
        };
    }

    public bool IsVisible => AppWindow.IsVisible;

    /// <summary>Esc in the card, or the system asked to close it.</summary>
    public event EventHandler? Dismissed;

    /// <summary>The card lost the focus.</summary>
    public event EventHandler? Deactivated;

    /// <summary>The material and the frame's colours for <paramref name="colors" />; again on theme changes.</summary>
    public void Style(ThemeColors colors)
    {
        // The flyout's acrylic in the theme's tone, active-looking with or without the focus (FlyoutAcrylic).
        var backdrop = (colors.UseAcrylic, colors.IsLight);
        if (_backdrop != backdrop)
        {
            SystemBackdrop = colors.UseAcrylic ? new FlyoutAcrylic(colors.IsLight) : null;
            _backdrop = backdrop;
        }

        PlatformWindows.SetDwm(_hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, colors.IsLight ? 0 : 1);
    }

    /// <summary>The tallest card that fits next to the tray, in device-independent units.</summary>
    public double MaxCardHeight()
    {
        var area = _trayArea();
        return area.Work.Height / area.Scale - 2 * MarginDip;
    }

    /// <summary>
    ///     The same edge <see cref="ScreenGeometry.CardOrigin" /> puts the card at: a taskbar on the left or right keeps
    ///     its tray at the bottom.
    /// </summary>
    public CardDirection Direction()
    {
        return _trayArea().Edge == TaskbarEdge.Top ? CardDirection.Downward : CardDirection.Upward;
    }

    /// <summary>Sizes the card, puts it next to the tray icon and brings it forward.</summary>
    public void Show(Size size)
    {
        Place(size);
        AppWindow.Show(true);
        Activate();
        SetForegroundWindow(_hwnd);
    }

    public void Resize(Size size)
    {
        Place(size);
    }

    public void Hide()
    {
        AppWindow.Hide();
    }

    /// <summary>Shown off-screen without taking the focus, for --screenshots.</summary>
    public void ShowForCapture(Size size)
    {
        var app = AppWindow;
        var scale = _trayArea().Scale;
        ResizeClientExactly(app,
            new SizeInt32((int)Math.Round(size.Width * scale), (int)Math.Round(size.Height * scale)));
        app.Move(new PointInt32(ScreenGeometry.OffScreen, ScreenGeometry.OffScreen));
        app.Show(false);
    }

    /// <summary>Sizes the client area (DIPs × monitor scale) and puts the window in the corner next to the tray.</summary>
    private void Place(Size size)
    {
        var area = _trayArea();
        var app = AppWindow;
        ResizeClientExactly(app,
            new SizeInt32((int)Math.Round(size.Width * area.Scale), (int)Math.Round(size.Height * area.Scale)));
        var outer = app.Size;
        var (x, y) =
            ScreenGeometry.CardOrigin(area, outer.Width, outer.Height, (int)Math.Round(MarginDip * area.Scale));
        app.Move(new PointInt32(x, y));
    }

    /// <summary>Without a title bar AppWindow may still add the caption height to the client; it is measured and taken back off.</summary>
    private static void ResizeClientExactly(AppWindow app, SizeInt32 client)
    {
        if (app.ClientSize == client) return;

        app.ResizeClient(client);
        var extra = app.ClientSize.Height - client.Height;
        if (extra != 0) app.ResizeClient(new SizeInt32(client.Width, client.Height - extra));
    }
}
