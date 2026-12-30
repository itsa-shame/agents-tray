using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Platform.Card;
using AgentsToolkit.WinUI.Platform.Sessions;
using AgentsToolkit.WinUI.Platform.Shortcuts;
using AgentsToolkit.WinUI.Platform.Theme;
using AgentsToolkit.WinUI.Platform.Tray;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace AgentsToolkit.WinUI.Platform.Shell;

/// <summary>
///     Windows: a Shell_NotifyIcon tray icon with a Win32 menu, global shortcuts, the desktop theme from the registry,
///     and a session's Windows Terminal tab brought forward through UI Automation.
/// </summary>
public sealed class WindowsShell(ILoggerFactory loggers) : IPlatformShell
{
    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-toolkit-cli.exe");

    public TrayIconFormat TrayIconFormat => new(ScreenGeometry.TrayIconSize(), false);

    private readonly HotkeyRecorder _recorder = new(loggers.CreateLogger<HotkeyRecorder>());
    private GlobalHotkeys? _hotkeys;
    private bool _lightApps;
    private TrayIcon? _tray;

    public void Dispose()
    {
        _recorder.Dispose();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _tray?.Dispose();
        _tray = null;
    }

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;
    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public ThemeInfo ReadTheme()
    {
        var theme = WindowsTheme.Read();
        _lightApps = theme.LightApps;
        return theme;
    }

    public void StartTray()
    {
        _tray = new TrayIcon(loggers.CreateLogger<TrayIcon>());
        _tray.Activated += (_, _) => TrayActivated?.Invoke(this, EventArgs.Empty);
        _tray.ContextMenuRequested += (_, _) => TrayMenuRequested?.Invoke(this, EventArgs.Empty);
        _tray.SystemThemeChanged += (_, _) => ThemeChanged?.Invoke(this, EventArgs.Empty);
        _tray.HotkeyMessage += (_, id) =>
        {
            if (GlobalHotkeys.ActionOf(id) is { } action) HotkeyPressed?.Invoke(this, action);
        };
        _hotkeys = new GlobalHotkeys(_tray.Handle, loggers.CreateLogger<GlobalHotkeys>());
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

    public bool FocusSession(int pid)
    {
        return TerminalFocus.Focus(pid);
    }

    public bool ActivateWindow(long window)
    {
        return TerminalFocus.Activate((IntPtr)window);
    }

    public async Task<string?> PickFolderAsync(Window owner, string initialFolder)
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    public async Task<string?> PickFileAsync(Window owner)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    /// <summary>The monitor around the tray icon, or around the taskbar while the icon sits in the overflow flyout.</summary>
    internal MonitorArea TrayArea()
    {
        return ScreenGeometry.MonitorAround(_tray?.IconRect() ?? ScreenGeometry.TaskbarRect());
    }
}
