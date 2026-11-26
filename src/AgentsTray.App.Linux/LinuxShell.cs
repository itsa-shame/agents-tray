using AgentsTray.App.Linux.DBus;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Platform;

namespace AgentsTray.App.Linux;

/// <summary>
/// Linux (GTK4): a StatusNotifierItem tray icon with a DBusMenu, the card as an undecorated GTK
/// window. Wayland lets the compositor place windows, so the card goes where the compositor puts a
/// new window (README: a Hyprland rule floats it next to the bar). Focusing a session's terminal
/// works under Hyprland (hyprctl).
/// </summary>
public sealed class LinuxShell : IPlatformShell
{
    private const int TrayPixels = 32;

    private readonly FileLog _log;
    private readonly StatusNotifierItem _item;
    private readonly DBusMenu _menu;
    private TaskCompletionSource? _menuRequest;
    private bool _themeHooked;

    public LinuxShell(FileLog log)
    {
        _log = log;
        _menu = new DBusMenu(OnUiThreadAsync, RequestMenuAsync);
        _item = new StatusNotifierItem(log, _menu);
        _item.Activated += (_, _) => _ = OnUiThreadAsync(() => TrayActivated?.Invoke(this, EventArgs.Empty));
        // A host without dbusmenu asks for a context menu, which only the panel could draw: open the card instead.
        _item.ContextMenuRequested += (_, _) => _ = OnUiThreadAsync(() => TrayActivated?.Invoke(this, EventArgs.Empty));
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

    /// <summary>Not raised: the history and the settings open inside the card here, which Esc does not reach.</summary>
    public event EventHandler<Window>? PanelWindowDismissed
    {
        add { }
        remove { }
    }

    /// <summary>Not raised: Wayland has no global shortcuts; the compositor binds `agents-tray --show` instead.</summary>
    public event EventHandler<HotkeyAction>? HotkeyPressed
    {
        add { }
        remove { }
    }

    /// <summary>A second window is not set up here yet (GTK windows untested), so the history and the settings open inside the card.</summary>
    public bool PanelsInWindows => false;

    public bool SupportsHotkeys => false;

    public HostOs Os => HostOs.Linux;

    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-tray-cli");

    public TrayIconFormat TrayIconFormat => new(TrayPixels, Template: false);

    public ThemeInfo ReadTheme()
    {
        if (!_themeHooked && Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
            _themeHooked = true;
        }

        var light = Application.Current?.RequestedTheme == AppTheme.Light;
        return new ThemeInfo(light, Transparency: false, Accent: null, LightPanel: light);
    }

    public void StartTray()
    {
        _ = StartTrayAsync();
    }

    public void UpdateTray(IconBitmap icon, string tooltip) => _item.Update(icon, tooltip);

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        _menu.Update(menu);
        _menuRequest?.TrySetResult();
    }

    /// <summary>Not yet: the card would need a GTK popover menu.</summary>
    public bool ShowCardMenu(Window window, IReadOnlyList<MenuEntry> menu) => false;

    public void StyleCard(Window window, ThemeColors colors)
    {
        if (Native(window) is { } native)
        {
            native.SetDecorated(false);
            native.SetResizable(false);
            native.SetTitle("Agents");
        }
    }

    public double MaxCardHeight(Window window)
    {
        var display = DeviceDisplayHeight();
        return display > 0 ? display - 96 : 900;
    }

    public void ShowCard(Window window, Size size)
    {
        ResizeCard(window, size);
        Native(window)?.Present();
    }

    public void ResizeCard(Window window, Size size)
    {
        // A non-resizable GTK window takes its content's size, so the content is sized.
        if (window.Page is ContentPage { Content: { } content })
        {
            content.WidthRequest = size.Width;
            content.HeightRequest = size.Height;
        }

        window.Width = size.Width;
        window.Height = size.Height;
    }

    public void HideCard(Window window) => Native(window)?.SetVisible(false);

    public void ShowCardForCapture(Window window, Size size) => ShowCard(window, size);

    public bool FocusSession(int pid) =>
        Environment.GetEnvironmentVariable(LinuxSessionFocus.HyprlandVariable) is { Length: > 0 }
        && LinuxSessionFocus.Focus(pid, new ProcessCommandRunner(), LinuxSessionFocus.ReadParent);

    public Task<string?> PickFolderAsync(Window window, string initialFolder) =>
        LinuxFolderPicker.PickAsync(Native(window), initialFolder, _log);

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

    public void Dispose() => _item.DisposeAsync().AsTask().GetAwaiter().GetResult();

    private static Gtk.Window? Native(Window window) => window.Handler?.PlatformView as Gtk.Window;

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
        try
        {
            await _item.StartAsync();
            await RequestMenuAsync();
        }
        catch (Exception error) when (error is Tmds.DBus.Protocol.DBusExceptionBase or InvalidOperationException or IOException)
        {
            _log.Error("tray: no D-Bus session bus, so no tray icon", error);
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
