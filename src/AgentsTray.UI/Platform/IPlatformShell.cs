using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.Platform;

namespace AgentsTray.UI.Platform;

/// <summary>What the desktop says about its look: app light/dark, transparency, accent, panel light/dark.</summary>
public sealed record ThemeInfo(bool LightApps, bool Transparency, Rgba? Accent, bool LightPanel);

/// <summary>The tray icon's pixels per side and whether it is a menu-bar template image (macOS).</summary>
public readonly record struct TrayIconFormat(int Size, bool Template);

/// <summary>
/// Everything that differs per desktop: the tray icon and its menu, the card window's chrome and
/// place, theme, focusing a terminal, picking a folder. Each platform head implements it; the shared
/// controller calls it on the UI thread unless a member says otherwise.
/// </summary>
public interface IPlatformShell : IDisposable
{
    HostOs Os { get; }

    /// <summary>Where agents-tray-cli lives.</summary>
    string CliPath { get; }

    TrayIconFormat TrayIconFormat { get; }

    /// <summary>Left click (or the platform's primary action) on the tray icon.</summary>
    event EventHandler? TrayActivated;

    /// <summary>Right click (or the platform's menu action) on the tray icon.</summary>
    event EventHandler? TrayMenuRequested;

    /// <summary>Light/dark mode, transparency or accent colour changed.</summary>
    event EventHandler? ThemeChanged;

    /// <summary>Esc in the card.</summary>
    event EventHandler? CardDismissed;

    /// <summary>
    /// The card lost the focus by a route MAUI's Window.Deactivated does not report reliably (macOS: another app
    /// became active); the controller treats it like Deactivated. Not raised where Deactivated suffices.
    /// </summary>
    event EventHandler? CardDeactivated
    {
        add { }
        remove { }
    }

    /// <summary>Esc in a panel window (history, settings); the argument is that window.</summary>
    event EventHandler<Window>? PanelWindowDismissed;

    /// <summary>A global shortcut from <see cref="RegisterHotkeys"/> was pressed.</summary>
    event EventHandler<HotkeyAction>? HotkeyPressed;

    /// <summary>
    /// Whether the session history and the settings open in windows of their own (Windows); elsewhere
    /// they open inside the card.
    /// </summary>
    bool PanelsInWindows { get; }

    /// <summary>Whether global shortcuts work here (Windows).</summary>
    bool SupportsHotkeys { get; }

    ThemeInfo ReadTheme();

    /// <summary>Creates the tray icon. Called once after the card window exists.</summary>
    void StartTray();

    void UpdateTray(IconBitmap icon, string tooltip);

    void ShowTrayMenu(IReadOnlyList<MenuEntry> menu);

    /// <summary>
    /// Shows a menu at the pointer over the card and runs the chosen entry. False where the platform has
    /// no such menu yet; the caller then picks for the user.
    /// </summary>
    bool ShowCardMenu(Window window, IReadOnlyList<MenuEntry> menu);

    /// <summary>Applies the card's chrome (no title bar, not in the taskbar) and material for <paramref name="colors"/>; called again on theme changes.</summary>
    void StyleCard(Window window, ThemeColors colors);

    /// <summary>The tallest card that fits next to the tray, in device-independent units.</summary>
    double MaxCardHeight(Window window);

    /// <summary>Sizes the card, puts it next to the tray icon and brings it forward.</summary>
    void ShowCard(Window window, Size size);

    void ResizeCard(Window window, Size size);

    void HideCard(Window window);

    /// <summary>
    /// Shows the card for --screenshots without taking the focus or appearing on screen where the
    /// platform allows it (off-screen on Windows); elsewhere the same as <see cref="ShowCard"/>.
    /// </summary>
    void ShowCardForCapture(Window window, Size size);

    /// <summary>Brings a session's terminal forward. Runs on a background thread.</summary>
    bool FocusSession(int pid);

    /// <summary>A folder the user picks, or null when they cancel.</summary>
    Task<string?> PickFolderAsync(Window window, string initialFolder);

    /// <summary>Applies the theme to a panel window's frame (no minimize or maximize, Esc closes); called again on theme changes.</summary>
    void StylePanelWindow(Window window, ThemeColors colors);

    /// <summary>Sizes a panel window, centres it on the screen of the tray icon and brings it forward.</summary>
    void ShowPanelWindow(Window window, Size size);

    /// <summary>Shows a panel window for --screenshots, off-screen where the platform allows it.</summary>
    void ShowPanelWindowForCapture(Window window, Size size);

    /// <summary>
    /// Registers the global shortcuts in place of the earlier ones. Returns the actions whose shortcut
    /// could not be registered (another app holds it).
    /// </summary>
    IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys);

    /// <summary>
    /// Waits for the next key combination pressed anywhere and keeps it (and the registered shortcuts)
    /// from reaching other apps meanwhile. Null when Esc cancels it or shortcuts are not supported.
    /// </summary>
    Task<KeyChord?> RecordHotkeyAsync();

    /// <summary>Stops a <see cref="RecordHotkeyAsync"/> in progress; it returns null.</summary>
    void CancelHotkeyRecording();
}
