using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;
using CoreGraphics;
using Foundation;
using UIKit;
using static AgentsTray.App.Mac.ObjC;

namespace AgentsTray.App.Mac;

/// <summary>
/// macOS (Mac Catalyst): a template icon in the menu bar with an NSMenu, the card as a window under
/// the icon without a title bar, shown and hidden with the app (a menu-bar app has no Dock icon).
/// Focusing a session's tab goes through AppleScript (Terminal.app, iTerm2).
/// </summary>
public sealed class MacShell(FileLog log) : IPlatformShell
{
    private const int TrayPixels = 36; // 18 pt at 2x
    private const double Gap = 6;
    private const double ScreenMargin = 8;

    private StatusItem? _status;
    private bool _themeHooked;

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;
    /// <summary>Not raised: the card closes when it loses focus or the icon is clicked again.</summary>
    public event EventHandler? CardDismissed
    {
        add { }
        remove { }
    }

    /// <summary>Not raised: the history and the settings open inside the card here, which Esc does not reach.</summary>
    public event EventHandler<Window>? PanelWindowDismissed
    {
        add { }
        remove { }
    }

    /// <summary>Not raised: no global shortcuts here (Carbon hot keys are untested).</summary>
    public event EventHandler<HotkeyAction>? HotkeyPressed
    {
        add { }
        remove { }
    }

    /// <summary>A second window is not set up here yet (Catalyst scenes untested), so the history and the settings open inside the card.</summary>
    public bool PanelsInWindows => false;

    public bool SupportsHotkeys => false;

    public HostOs Os => HostOs.MacOS;

    /// <summary>The installer puts the CLI next to the app's data: the .app bundle stays sealed.</summary>
    public string CliPath => Path.Combine(AppPaths.Default().BinDir, "agents-tray-cli");

    public TrayIconFormat TrayIconFormat => new(TrayPixels, Template: true);

    public ThemeInfo ReadTheme()
    {
        if (!_themeHooked && Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
            _themeHooked = true;
        }

        var light = Application.Current?.RequestedTheme != AppTheme.Dark;
        return new ThemeInfo(light, Transparency: false, MacAccent.Read(log), light);
    }

    public void StartTray()
    {
        _status = new StatusItem();
        _status.Activated += (_, _) => TrayActivated?.Invoke(this, EventArgs.Empty);
        _status.MenuRequested += (_, _) => TrayMenuRequested?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateTray(IconBitmap icon, string tooltip) => _status?.Update(icon, tooltip);

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu) => _status?.ShowMenu(menu);

    /// <summary>Not yet: a menu over a Catalyst scene needs its NSView.</summary>
    public bool ShowCardMenu(Window window, IReadOnlyList<MenuEntry> menu) => false;

    public void StyleCard(Window window, ThemeColors colors)
    {
        if (Scene(window) is not { } scene)
        {
            return;
        }

        if (scene.Titlebar is { } titlebar)
        {
            titlebar.TitleVisibility = UITitlebarTitleVisibility.Hidden;
            titlebar.Toolbar = null;
        }

        MacWindowTweaks.MakeFloatingPanel();
    }

    public double MaxCardHeight(Window window)
    {
        var visible = Rect(MainScreen(), "visibleFrame");
        return visible.Height - 2 * ScreenMargin;
    }

    public void ShowCard(Window window, Size size)
    {
        Place(window, size);
        Send(SharedApp, Sel("unhide:"), IntPtr.Zero);
        SendBool(SharedApp, Sel("activateIgnoringOtherApps:"), true);
    }

    public void ResizeCard(Window window, Size size) => Place(window, size);

    public void HideCard(Window window) => Send(SharedApp, Sel("hide:"), IntPtr.Zero);

    public void ShowCardForCapture(Window window, Size size) => ShowCard(window, size);

    public bool FocusSession(int pid) => MacSessionFocus.Focus(pid, new ProcessCommandRunner(), Directory.Exists);

    public Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        var root = (window.Handler?.PlatformView as UIWindow)?.RootViewController;
        if (root is null)
        {
            return Task.FromResult<string?>(null);
        }

        var result = new TaskCompletionSource<string?>();
        var picker = new UIDocumentPickerViewController([UniformTypeIdentifiers.UTTypes.Folder], asCopy: false)
        {
            DirectoryUrl = NSUrl.FromFilename(initialFolder),
        };
        picker.DidPickDocumentAtUrls += (_, e) => result.TrySetResult(e.Urls.FirstOrDefault()?.Path);
        picker.WasCancelled += (_, _) => result.TrySetResult(null);
        root.PresentViewController(picker, true, null);
        return result.Task;
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
    }

    public void ShowPanelWindow(Window window, Size size)
    {
    }

    public void ShowPanelWindowForCapture(Window window, Size size)
    {
    }

    public IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys) => [];

    public Task<KeyChord?> RecordHotkeyAsync() => Task.FromResult<KeyChord?>(null);

    public void CancelHotkeyRecording()
    {
    }

    public void Dispose()
    {
        _status?.Dispose();
        _status = null;
    }

    private static UIWindowScene? Scene(Window window) => (window.Handler?.PlatformView as UIWindow)?.WindowScene;

    private static IntPtr MainScreen() => Send(Class("NSScreen"), Sel("mainScreen"));

    /// <summary>
    /// Under the menu-bar icon, centred on it and kept on screen. AppKit frames start at the bottom
    /// left; the scene's system frame starts at the top left.
    /// </summary>
    private void Place(Window window, Size size)
    {
        if (Scene(window) is not { } scene)
        {
            return;
        }

        var screen = Rect(MainScreen(), "frame");
        var visible = Rect(MainScreen(), "visibleFrame");
        var icon = _status?.Frame() ?? CGRect.Empty;
        var menuBarBottom = screen.Height - (visible.Y + visible.Height);
        var anchorX = icon.IsEmpty ? visible.X + visible.Width : icon.X + icon.Width / 2;
        var x = Math.Clamp(anchorX - size.Width / 2, visible.X + ScreenMargin, visible.X + visible.Width - size.Width - ScreenMargin);
        var frame = new CGRect(x, menuBarBottom + Gap, size.Width, size.Height);
        var restrictions = scene.SizeRestrictions;
        if (restrictions is not null)
        {
            restrictions.MinimumSize = frame.Size;
            restrictions.MaximumSize = frame.Size;
        }

        scene.RequestGeometryUpdate(new UIWindowSceneGeometryPreferencesMac(frame), error =>
            log.Error("card: geometry update refused: " + error.LocalizedDescription));
    }
}
