using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.TestEngine.Storage;
using AgentsToolkit.WinUI.TestEngine.Storage.Models;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.TestEngine.Services.Shell;

/// <summary>
///     The Windows shell with the native parts made drivable and journaled. With the engine driving (no
///     <c>--ui-test-native</c>) the tray menu is recorded instead of shown (a native popup menu would block the UI thread),
///     the folder picker and shortcut recording wait for the client's answer, global shortcuts are not registered (a test
///     must not take the desktop's keys) and a session is not focused; the tray icon and the theme are the shell's own.
///     The engine raises the tray's and the shortcuts' events itself (<see cref="ActivateTray" />,
///     <see cref="RequestTrayMenuAsync" />, <see cref="PressHotkey" />).
/// </summary>
public sealed class EngineShell : IPlatformShell
{
    private readonly IPlatformShell _inner;
    private readonly ActionJournal _journal;
    private readonly bool _native;
    private TaskCompletionSource<IReadOnlyList<MenuEntry>>? _menuRequest;

    public EngineShell(IPlatformShell inner, ActionJournal journal, bool native)
    {
        _inner = inner;
        _journal = journal;
        _native = native;
        inner.TrayActivated += (sender, e) => TrayActivated?.Invoke(sender, e);
        inner.TrayMenuRequested += (sender, e) => TrayMenuRequested?.Invoke(sender, e);
        inner.HotkeyPressed += (sender, action) => HotkeyPressed?.Invoke(sender, action);
    }

    public string CliPath => _inner.CliPath;

    public string BackendPath => _inner.BackendPath;

    public TrayIconFormat TrayIconFormat => _inner.TrayIconFormat;

    /// <summary>The tray menu last shown, for <c>tray.menu</c> and <c>tray.invoke</c>.</summary>
    public IReadOnlyList<MenuEntry>? LastTrayMenu { get; private set; }

    /// <summary>The icon and tooltip the tray shows now, for <c>tray.state</c>; null before the tray started.</summary>
    public IconBitmap? TrayIcon { get; private set; }

    public string? TrayTooltip { get; private set; }

    public PendingAnswers<string?> Folders { get; } = new();

    public PendingAnswers<KeyChord?> Chords { get; } = new();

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

    /// <summary>A click on the tray icon.</summary>
    public void ActivateTray()
    {
        Note("tray", "activate", origin: JournalOrigin.Engine);
        TrayActivated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     A right click on the tray icon: the app builds its menu (after asking the backend for the recent folders) and
    ///     shows it through <see cref="ShowTrayMenu" />. The menu it shows within <paramref name="wait" />, else null.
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
        Note("hotkey", "pressed", new Dictionary<string, object?> { ["action"] = action.ToString() }, JournalOrigin.Engine);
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

    public bool FocusSession(int pid)
    {
        Note("shell", "focus-session", new Dictionary<string, object?> { ["pid"] = pid });
        return !_native || _inner.FocusSession(pid);
    }

    public bool ActivateWindow(long window)
    {
        Note("shell", "activate-window", new Dictionary<string, object?> { ["window"] = window });
        return !_native || _inner.ActivateWindow(window);
    }

    public async Task<string?> PickFolderAsync(Window owner, string initialFolder)
    {
        var args = new Dictionary<string, object?> { ["initialFolder"] = initialFolder };
        Note("picker", "requested", args);
        if (_native) return await _inner.PickFolderAsync(owner, initialFolder);

        var folder = await Folders.RequestAsync(args);
        Note("picker", folder is null ? "cancelled" : "answered", new Dictionary<string, object?> { ["folder"] = folder },
            JournalOrigin.Engine);
        return folder;
    }

    /// <summary>A file picker's answer comes the folder picker's way (<c>shell.answerPicker</c>): a path, or null.</summary>
    public async Task<string?> PickFileAsync(Window owner)
    {
        var args = new Dictionary<string, object?> { ["kind"] = "file" };
        Note("picker", "requested", args);
        if (_native) return await _inner.PickFileAsync(owner);

        var file = await Folders.RequestAsync(args);
        Note("picker", file is null ? "cancelled" : "answered", new Dictionary<string, object?> { ["file"] = file },
            JournalOrigin.Engine);
        return file;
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

    /// <summary>The card or a panel window showed or hid (the controller tells): journaled as the MAUI engine did.</summary>
    public void NoteWindow(string action)
    {
        Note("shell", action);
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
