using AgentsTray.App.WinUI.Card;
using AgentsTray.App.WinUI.Interop;
using AgentsTray.App.WinUI.Panels;
using AgentsTray.App.WinUI.Sessions;
using AgentsTray.App.WinUI.Shortcuts;
using AgentsTray.App.WinUI.Theme;
using AgentsTray.App.WinUI.Tray;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Design;
using Microsoft.Extensions.Logging;
using WinRT.Interop;
using Windows.Storage.Pickers;

using Application = Microsoft.Maui.Controls.Application;
using Window = Microsoft.Maui.Controls.Window;

namespace AgentsTray.App.WinUI.Shell;

/// <summary>
///     Windows: a Shell_NotifyIcon tray icon with a Win32 menu, the card as a flyout next to the tray
///     (<see cref="CardWindow" />), the panel windows centred on the tray's monitor (<see cref="PanelWindows" />), global
///     shortcuts, and a session's Windows Terminal tab brought forward through UI Automation.
/// </summary>
public sealed class WindowsShell : IPlatformShell
{
    public bool HistoryInWindow => true;

    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => true;

    /// <summary>A click on the icon opens the card; its menu comes on a right click.</summary>
    public bool TrayMenuOpensCard => false;

    /// <summary>Windows App SDK keeps its non-client input sink over the top 32 px of the client (AGENTS.md, Traps).</summary>
    public bool CaptionFixedOnTop => true;

    public HostOs Os => HostOs.Windows;

    public string CliPath => Path.Combine(AppContext.BaseDirectory, "agents-tray-cli.exe");

    public TrayIconFormat TrayIconFormat => new(ScreenGeometry.TrayIconSize(), false);

    private readonly CardWindow _card;
    private readonly ILoggerFactory _loggers;
    private readonly PanelWindows _panels;
    private readonly HotkeyRecorder _recorder;
    private GlobalHotkeys? _hotkeys;
    private bool _lightApps;
    private TrayIcon? _tray;

    public WindowsShell(ILoggerFactory loggers)
    {
        _loggers = loggers;
        _recorder = new HotkeyRecorder(loggers.CreateLogger<HotkeyRecorder>());
        _card = new CardWindow(TrayArea);
        _card.Dismissed += (_, _) => CardDismissed?.Invoke(this, EventArgs.Empty);
        _panels = new PanelWindows(TrayArea, loggers.CreateLogger<PanelWindows>());
        _panels.Dismissed += (_, window) => PanelWindowDismissed?.Invoke(this, window);
    }

    public void Dispose()
    {
        _recorder.Dispose();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _tray?.Dispose();
        _tray = null;
        _panels.Dispose();
    }

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;
    public event EventHandler? CardDismissed;
    public event EventHandler<Window>? PanelWindowDismissed;
    public event EventHandler<HotkeyAction>? HotkeyPressed;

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
        _card.Style(window, colors);
    }

    public double MaxCardHeight(Window window)
    {
        return _card.MaxHeight();
    }

    public CardDirection CardDirectionFor(Window window)
    {
        return _card.Direction();
    }

    public void ShowCard(Window window, Size size)
    {
        _card.Show(window, size);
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
        _card.ShowForCapture(window, size);
    }

    public bool FocusSession(int pid)
    {
        return TerminalFocus.Focus(pid);
    }

    public async Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        if (window.Native() is not { } native) return null;

        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(native));
        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        _panels.Style(window, colors);
    }

    public void ShowPanelWindow(Window window, Size size)
    {
        _panels.Show(window, size);
    }

    public void ShowPanelWindowForCapture(Window window, Size size)
    {
        _panels.ShowForCapture(window, size);
    }

    public void CloseWindow(Window window)
    {
        Application.Current?.CloseWindow(window);
    }

    /// <summary>Nothing before opening: <see cref="ShowPanelWindow" /> sizes and centres the window once it exists.</summary>
    public void PreparePanelWindow(Window window, Size size)
    {
    }

    /// <summary>The monitor around the tray icon, or around the taskbar while the icon sits in the overflow flyout.</summary>
    private MonitorArea TrayArea()
    {
        return ScreenGeometry.MonitorAround(_tray?.IconRect() ?? ScreenGeometry.TaskbarRect());
    }
}
