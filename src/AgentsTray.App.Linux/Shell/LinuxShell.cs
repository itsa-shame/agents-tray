using System.Net.Sockets;
using AgentsTray.App.Linux.Card;
using AgentsTray.App.Linux.Interop;
using AgentsTray.App.Linux.Panels;
using AgentsTray.App.Linux.Tray;
using AgentsTray.App.Linux.Tray.Menu;
using AgentsTray.App.Linux.Tray.StatusNotifier;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Focus;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Design;
using Microsoft.Extensions.Logging;
using Tmds.DBus.Protocol;

namespace AgentsTray.App.Linux.Shell;

/// <summary>
///     Linux (GTK4): a StatusNotifierItem tray icon with a DBusMenu, the card as an undecorated GTK window placed under
///     the clicked icon where the display allows it (<see cref="CardWindow" />), the panel windows framed like GNOME's
///     own apps (<see cref="PanelWindows" />). Focusing a session's terminal works under Hyprland (hyprctl).
/// </summary>
public sealed class LinuxShell : IPlatformShell
{
    /// <summary>
    ///     The history and the settings need more room than the card: windows of their own, which GNOME centres on the screen
    ///     (<see cref="PanelWindows" />).
    /// </summary>
    public bool HistoryInWindow => true;

    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => false;

    public bool TrayMenuOpensCard => true;

    /// <summary>The undecorated GTK window takes clicks over its whole surface.</summary>
    public bool CaptionFixedOnTop => false;

    public HostOs Os => HostOs.Linux;

    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-tray-cli");

    public TrayIconFormat TrayIconFormat => new(TrayPixels, false);

    private const int TrayPixels = 32;

    private readonly CardWindow _card;
    private readonly StatusNotifierItem _item;
    private readonly ILogger<LinuxShell> _logger;
    private readonly ILoggerFactory _loggers;
    private readonly DBusMenu _menu;
    private readonly PanelWindows _panels;
    private TaskCompletionSource? _menuRequest;
    private bool _themeHooked;

    public LinuxShell(ILoggerFactory loggers)
    {
        _loggers = loggers;
        _logger = loggers.CreateLogger<LinuxShell>();
        _card = new CardWindow(loggers.CreateLogger<CardWindow>());
        _panels = new PanelWindows(loggers);
        _panels.Dismissed += (_, window) => PanelWindowDismissed?.Invoke(this, window);
        _menu = new DBusMenu(OnUiThreadAsync, RequestMenuAsync, loggers.CreateLogger<DBusMenu>());
        _item = new StatusNotifierItem(loggers.CreateLogger<StatusNotifierItem>(), _menu);
        _item.Activated += (_, click) => _ = OnUiThreadAsync(() => Activate(click));
        // A host without dbusmenu asks for a context menu, which only the panel could draw: open the card instead.
        _item.ContextMenuRequested += (_, click) => _ = OnUiThreadAsync(() => Activate(click));
    }

    public void Dispose()
    {
        _item.Dispose();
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
    public event EventHandler<Window>? PanelWindowDismissed;

    /// <summary>Not raised: Wayland has no global shortcuts; the compositor binds `agents-tray --show` instead.</summary>
    public event EventHandler<HotkeyAction>? HotkeyPressed
    {
        add { }
        remove { }
    }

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
        if (Application.Current?.Windows.FirstOrDefault()?.Native() is { } native)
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

    public void StyleCard(Window window, ThemeColors colors)
    {
        _card.Style(window);
    }

    public double MaxCardHeight(Window window)
    {
        return _card.MaxHeight(window);
    }

    public CardDirection CardDirectionFor(Window window)
    {
        return _card.Direction(window);
    }

    public void ShowCard(Window window, Size size)
    {
        _card.Show(window, size, _item.TakeActivationToken());
    }

    public void ResizeCard(Window window, Size size)
    {
        _card.Resize(window, size);
    }

    public void HideCard(Window window)
    {
        _card.Hide(window);
    }

    public void ShowCardForCapture(Window window, Size size)
    {
        ShowCard(window, size);
    }

    public bool FocusSession(int pid)
    {
        return Environment.GetEnvironmentVariable(LinuxSessionFocus.HyprlandVariable) is { Length: > 0 }
               && LinuxSessionFocus.Focus(pid, new ProcessCommandRunner(), LinuxSessionFocus.ReadParent);
    }

    public Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        return LinuxFolderPicker.PickAsync(window.Native(), initialFolder,
            _loggers.CreateLogger(typeof(LinuxFolderPicker)));
    }

    public void PreparePanelWindow(Window window, Size size)
    {
        _panels.Prepare(window, size);
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        _panels.Style(window, colors);
    }

    public void ShowPanelWindow(Window window, Size size)
    {
        _panels.Show(window);
    }

    public void ShowPanelWindowForCapture(Window window, Size size)
    {
    }

    public void CloseWindow(Window window)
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

    private void Activate(TrayClick click)
    {
        _card.RememberClick(click);
        TrayActivated?.Invoke(this, EventArgs.Empty);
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
