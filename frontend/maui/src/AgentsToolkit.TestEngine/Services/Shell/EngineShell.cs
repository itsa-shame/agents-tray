using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.TestEngine.Services.Recording;
using AgentsToolkit.TestEngine.Services.Ui;
using AgentsToolkit.TestEngine.Storage;
using AgentsToolkit.TestEngine.Storage.Models;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Design;

namespace AgentsToolkit.TestEngine.Services.Shell;

/// <summary>
///     The head's platform shell with the native parts made drivable and journaled. With the engine driving (no
///     <c>--ui-test-native</c>) the tray menu is recorded instead of shown (a native popup menu would block the UI
///     thread), the folder picker and shortcut recording wait for the client's answer, global shortcuts are not
///     registered (a test must not take the desktop's keys) and a session is not focused; everything else — the tray
///     icon, the windows, their chrome and places — is the head's own. The engine raises the tray's and the shortcuts'
///     events itself (<see cref="ActivateTray" />, <see cref="RequestTrayMenuAsync" />, <see cref="PressHotkey" />).
/// </summary>
public sealed class EngineShell : IPlatformShell
{
    public HostOs Os => _inner.Os;

    public string CliPath => _inner.CliPath;

    public string BackendPath => _inner.BackendPath;

    public TrayIconFormat TrayIconFormat => _inner.TrayIconFormat;

    public bool HistoryInWindow => _inner.HistoryInWindow;

    public bool SettingsInWindow => _inner.SettingsInWindow;

    public bool SupportsHotkeys => _inner.SupportsHotkeys;

    public bool TrayMenuOpensCard => _inner.TrayMenuOpensCard;

    public bool CaptionFixedOnTop => _inner.CaptionFixedOnTop;

    /// <summary>The tray menu last shown, for <c>tray.menu</c> and <c>tray.invoke</c>.</summary>
    public IReadOnlyList<MenuEntry>? LastTrayMenu { get; private set; }

    /// <summary>The icon and tooltip the tray shows now, for <c>tray.state</c>; null before the tray started.</summary>
    public IconBitmap? TrayIcon { get; private set; }

    public string? TrayTooltip { get; private set; }

    public PendingAnswers<string?> Folders { get; } = new();

    public PendingAnswers<KeyChord?> Chords { get; } = new();

    private readonly IPlatformShell _inner;
    private readonly ActionJournal _journal;
    private readonly bool _native;
    private readonly InputRecorder _recorder;
    private TaskCompletionSource<IReadOnlyList<MenuEntry>>? _menuRequest;

    public EngineShell(IPlatformShell inner, ActionJournal journal, InputRecorder recorder, bool native)
    {
        _inner = inner;
        _journal = journal;
        _recorder = recorder;
        _native = native;
        inner.TrayActivated += (sender, e) => TrayActivated?.Invoke(sender, e);
        inner.TrayMenuRequested += (sender, e) => TrayMenuRequested?.Invoke(sender, e);
        inner.HotkeyPressed += (sender, action) => HotkeyPressed?.Invoke(sender, action);
        // Where the system closes a panel window without MAUI's Destroying (Mac Catalyst), the journal hears of it here.
        inner.PanelWindowClosed += (_, window) =>
        {
            VisualTree.MarkClosed(window);
            _journal.Append(new JournalEntry(JournalOrigin.App, "window", "closed", VisualTree.WindowName(window)));
        };
    }

    public void Dispose()
    {
        Folders.CancelAll(null);
        Chords.CancelAll(null);
        _inner.Dispose();
    }

    public event EventHandler? TrayActivated;

    public event EventHandler? TrayMenuRequested;

    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public event EventHandler? ThemeChanged
    {
        add => _inner.ThemeChanged += value;
        remove => _inner.ThemeChanged -= value;
    }

    public event EventHandler? CardDismissed
    {
        add => _inner.CardDismissed += value;
        remove => _inner.CardDismissed -= value;
    }

    public event EventHandler? CardDeactivated
    {
        add => _inner.CardDeactivated += value;
        remove => _inner.CardDeactivated -= value;
    }

    public event EventHandler<Window>? PanelWindowDismissed
    {
        add => _inner.PanelWindowDismissed += value;
        remove => _inner.PanelWindowDismissed -= value;
    }

    public event EventHandler<Window>? PanelWindowClosed
    {
        add => _inner.PanelWindowClosed += value;
        remove => _inner.PanelWindowClosed -= value;
    }

    /// <summary>A click on the tray icon.</summary>
    public void ActivateTray()
    {
        Note("tray", "activate", origin: JournalOrigin.Engine);
        TrayActivated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     A right click on the tray icon: the app builds its menu (after asking the backend for the recent folders) and
    ///     shows it through <see cref="ShowTrayMenu" />. The menu it shows within <paramref name="wait" />, else null.
    ///     Called on the UI thread.
    /// </summary>
    public Task<IReadOnlyList<MenuEntry>?> RequestTrayMenuAsync(TimeSpan wait)
    {
        var shown = new TaskCompletionSource<IReadOnlyList<MenuEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _menuRequest = shown;
        Note("tray", "menu-requested", origin: JournalOrigin.Engine);
        TrayMenuRequested?.Invoke(this, EventArgs.Empty);
        return WaitForMenuAsync(shown.Task, wait);
    }

    public void PressHotkey(HotkeyAction action)
    {
        Note("hotkey", "pressed", new Dictionary<string, object?> { ["action"] = action.ToString() },
            JournalOrigin.Engine);
        HotkeyPressed?.Invoke(this, action);
    }

    public ThemeInfo ReadTheme()
    {
        return _inner.ReadTheme();
    }

    public void StartTray()
    {
        _inner.StartTray();
    }

    public void UpdateTray(IconBitmap icon, string tooltip)
    {
        TrayIcon = icon;
        TrayTooltip = tooltip;
        _inner.UpdateTray(icon, tooltip);
    }

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        LastTrayMenu = menu;
        Interlocked.Exchange(ref _menuRequest, null)?.TrySetResult(menu);
        Note("menu", "shown", new Dictionary<string, object?> { ["menu"] = "tray", ["entries"] = MenuData.Of(menu) });
        if (_native) _inner.ShowTrayMenu(menu);
    }

    public void StyleCard(Window window, ThemeColors colors)
    {
        _inner.StyleCard(window, colors);
    }

    public double MaxCardHeight(Window window)
    {
        return _inner.MaxCardHeight(window);
    }

    public CardDirection CardDirectionFor(Window window)
    {
        return _inner.CardDirectionFor(window);
    }

    public void ShowCard(Window window, Size size)
    {
        VisualTree.MarkShown(window);
        _recorder.AttachWindow(window);
        Note("shell", "card-shown");
        _inner.ShowCard(window, size);
    }

    public void ResizeCard(Window window, Size size)
    {
        _inner.ResizeCard(window, size);
    }

    public void HideCard(Window window)
    {
        Note("shell", "card-hidden");
        _inner.HideCard(window);
    }

    public void ShowCardForCapture(Window window, Size size)
    {
        _recorder.AttachWindow(window);
        _inner.ShowCardForCapture(window, size);
    }

    public bool FocusSession(int pid)
    {
        Note("shell", "focus-session", new Dictionary<string, object?> { ["pid"] = pid });
        return !_native || _inner.FocusSession(pid);
    }

    public async Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        var args = new Dictionary<string, object?> { ["initialFolder"] = initialFolder };
        Note("picker", "requested", args);
        if (_native) return await _inner.PickFolderAsync(window, initialFolder);

        var folder = await Folders.RequestAsync(args);
        Note("picker", folder is null ? "cancelled" : "answered",
            new Dictionary<string, object?> { ["folder"] = folder }, JournalOrigin.Engine);
        return folder;
    }

    public void PreparePanelWindow(Window window, Size size)
    {
        _inner.PreparePanelWindow(window, size);
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        _inner.StylePanelWindow(window, colors);
    }

    public void ShowPanelWindow(Window window, Size size)
    {
        VisualTree.MarkShown(window);
        _recorder.AttachWindow(window);
        _inner.ShowPanelWindow(window, size);
    }

    public void ShowPanelWindowForCapture(Window window, Size size)
    {
        _recorder.AttachWindow(window);
        _inner.ShowPanelWindowForCapture(window, size);
    }

    public void CloseWindow(Window window)
    {
        _inner.CloseWindow(window);
    }

    public IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys)
    {
        Note("hotkey", "registered", new Dictionary<string, object?> { ["hotkeys"] = hotkeys.ToString() });
        return _native ? _inner.RegisterHotkeys(hotkeys) : [];
    }

    public async Task<KeyChord?> RecordHotkeyAsync()
    {
        Note("hotkey", "recording");
        if (_native) return await _inner.RecordHotkeyAsync();

        var chord = await Chords.RequestAsync(new Dictionary<string, object?> { ["recording"] = true });
        Note("hotkey", chord is null ? "recording-cancelled" : "recorded",
            new Dictionary<string, object?> { ["chord"] = chord?.ToString() }, JournalOrigin.Engine);
        return chord;
    }

    public void CancelHotkeyRecording()
    {
        if (_native)
            _inner.CancelHotkeyRecording();
        else
            Chords.CancelAll(null);
    }

    private void Note(string kind, string action, IReadOnlyDictionary<string, object?>? args = null,
        JournalOrigin origin = JournalOrigin.App)
    {
        _journal.Append(new JournalEntry(origin, kind, action, Args: args));
    }

    private static async Task<IReadOnlyList<MenuEntry>?> WaitForMenuAsync(Task<IReadOnlyList<MenuEntry>> shown,
        TimeSpan wait)
    {
        return await Task.WhenAny(shown, Task.Delay(wait)) == shown ? await shown : null;
    }
}
