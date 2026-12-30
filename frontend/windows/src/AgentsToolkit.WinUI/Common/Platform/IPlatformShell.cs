using AgentsToolkit.Client;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>
///     What the client asks of the desktop outside its own windows: the tray icon and its menu, theme, global
///     shortcuts, focusing a terminal, picking a folder. The windows place themselves (<c>CardWindow</c>,
///     <c>PanelWindow</c>); a test build's engine wraps this to answer pickers and record menus. Called on the UI thread
///     unless a member says otherwise.
/// </summary>
public interface IPlatformShell : IDisposable
{
    /// <summary>Where agents-toolkit-cli lives.</summary>
    string CliPath { get; }

    /// <summary>The backend the app starts when none runs: agents-toolkit-backend beside the CLI.</summary>
    string BackendPath => BackendExecutable.Beside(CliPath);

    TrayIconFormat TrayIconFormat { get; }

    /// <summary>Left click on the tray icon.</summary>
    event EventHandler? TrayActivated;

    /// <summary>Right click on the tray icon.</summary>
    event EventHandler? TrayMenuRequested;

    /// <summary>Light/dark mode, transparency or accent colour changed.</summary>
    event EventHandler? ThemeChanged;

    /// <summary>A global shortcut from <see cref="RegisterHotkeys" /> was pressed.</summary>
    event EventHandler<HotkeyAction>? HotkeyPressed;

    ThemeInfo ReadTheme();

    /// <summary>Creates the tray icon.</summary>
    void StartTray();

    void UpdateTray(IconBitmap icon, string tooltip);

    /// <summary>The tray icon's menu, native (it opens outside the card).</summary>
    void ShowTrayMenu(IReadOnlyList<MenuEntry> menu);

    /// <summary>
    ///     Finds a session's terminal by its process and brings it forward: for a session without a runner (started outside
    ///     the tray). Runs on a background thread.
    /// </summary>
    bool FocusSession(int pid);

    /// <summary>
    ///     Brings a window to the front that a session's runner named (its terminal, its tab already selected). Runs on a
    ///     background thread.
    /// </summary>
    bool ActivateWindow(long window);

    /// <summary>A folder the user picks, or null when they cancel.</summary>
    Task<string?> PickFolderAsync(Window owner, string initialFolder);

    /// <summary>A file the user picks (Add machine's private key), or null when they cancel.</summary>
    Task<string?> PickFileAsync(Window owner);

    /// <summary>
    ///     Registers the global shortcuts in place of the earlier ones. Returns the actions whose shortcut
    ///     could not be registered (another app holds it).
    /// </summary>
    IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys);

    /// <summary>
    ///     Waits for the next key combination pressed anywhere and keeps it (and the registered shortcuts)
    ///     from reaching other apps meanwhile. Null when Esc cancels it.
    /// </summary>
    Task<KeyChord?> RecordHotkeyAsync();

    /// <summary>Stops a <see cref="RecordHotkeyAsync" /> in progress; it returns null.</summary>
    void CancelHotkeyRecording();
}
