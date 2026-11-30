using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.Platform;

namespace AgentsTray.UI.Platform;

/// <summary>What the desktop says about its look: app light/dark, transparency, accent, panel light/dark.</summary>
public sealed record ThemeInfo(bool LightApps, bool Transparency, Rgba? Accent, bool LightPanel);

/// <summary>The tray icon's pixels per side and whether it is a menu-bar template image (macOS).</summary>
public readonly record struct TrayIconFormat(int Size, bool Template);

/// <summary>
///     Everything that differs per desktop: the tray icon and its menu, the card window's chrome and
///     place, theme, focusing a terminal, picking a folder. Each platform head implements it; the shared
///     controller calls it on the UI thread unless a member says otherwise.
/// </summary>
public interface IPlatformShell : IDisposable
{
    HostOs Os { get; }

    /// <summary>Where agents-tray-cli lives.</summary>
    string CliPath { get; }

    TrayIconFormat TrayIconFormat { get; }

    /// <summary>Whether the session history opens in a window of its own (Windows, Linux); elsewhere it opens inside the card.</summary>
    bool HistoryInWindow { get; }

    /// <summary>
    ///     Whether the settings open in a window of their own, centred on the screen (Windows, macOS); elsewhere inside
    ///     the card.
    /// </summary>
    bool SettingsInWindow { get; }

    /// <summary>Whether global shortcuts work here (Windows).</summary>
    bool SupportsHotkeys { get; }

    /// <summary>
    ///     Whether a click on the tray icon may open its menu instead of the card (Linux: GNOME's AppIndicator host opens the
    ///     menu on a single click): the menu then starts with "Open card".
    /// </summary>
    bool TrayMenuOpensCard { get; }

    /// <summary>
    ///     Whether the card's top 32 px are the window's caption, which takes no clicks (Windows: Windows App SDK's non-client
    ///     input sink): the title strip then stays on top in either direction, and nothing clickable goes there.
    /// </summary>
    bool CaptionFixedOnTop { get; }

    /// <summary>Left click (or the platform's primary action) on the tray icon.</summary>
    event EventHandler? TrayActivated;

    /// <summary>Right click (or the platform's menu action) on the tray icon.</summary>
    event EventHandler? TrayMenuRequested;

    /// <summary>Light/dark mode, transparency or accent colour changed.</summary>
    event EventHandler? ThemeChanged;

    /// <summary>Esc in the card.</summary>
    event EventHandler? CardDismissed;

    /// <summary>
    ///     The card lost the focus by a route MAUI's Window.Deactivated does not report reliably (macOS: another app
    ///     became active); the controller treats it like Deactivated. Not raised where Deactivated suffices.
    /// </summary>
    event EventHandler? CardDeactivated
    {
        add { }
        remove { }
    }

    /// <summary>Esc in a panel window (history, settings); the argument is that window.</summary>
    event EventHandler<Window>? PanelWindowDismissed;

    /// <summary>
    ///     A panel window was closed by the system (its close button, Cmd+W) where MAUI raises no Destroying for it (Mac
    ///     Catalyst); the controller treats it like Destroying. Not raised where Destroying suffices.
    /// </summary>
    event EventHandler<Window>? PanelWindowClosed
    {
        add { }
        remove { }
    }

    /// <summary>A global shortcut from <see cref="RegisterHotkeys" /> was pressed.</summary>
    event EventHandler<HotkeyAction>? HotkeyPressed;

    ThemeInfo ReadTheme();

    /// <summary>Creates the tray icon. Called once after the card window exists.</summary>
    void StartTray();

    void UpdateTray(IconBitmap icon, string tooltip);

    /// <summary>
    ///     The tray icon's menu, native (it opens outside the card); the card's own menus are drawn by the app
    ///     (MenuLayer).
    /// </summary>
    void ShowTrayMenu(IReadOnlyList<MenuEntry> menu);

    /// <summary>
    ///     Applies the card's chrome (no title bar, not in the taskbar) and material for <paramref name="colors" />;
    ///     called again on theme changes.
    /// </summary>
    void StyleCard(Window window, ThemeColors colors);

    /// <summary>The tallest card that fits next to the tray, in device-independent units.</summary>
    double MaxCardHeight(Window window);

    /// <summary>
    ///     Which way the card opens from the tray icon now: upward from a tray at the bottom of the screen, downward from one
    ///     at
    ///     the top. Asked before every show, since a taskbar or panel may have moved since the last one.
    /// </summary>
    CardDirection CardDirectionFor(Window window);

    /// <summary>Sizes the card, puts it next to the tray icon and brings it forward.</summary>
    void ShowCard(Window window, Size size);

    void ResizeCard(Window window, Size size);

    void HideCard(Window window);

    /// <summary>
    ///     Shows the card for --screenshots without taking the focus or appearing on screen where the
    ///     platform allows it (off-screen on Windows); elsewhere the same as <see cref="ShowCard" />.
    /// </summary>
    void ShowCardForCapture(Window window, Size size);

    /// <summary>Brings a session's terminal forward. Runs on a background thread.</summary>
    bool FocusSession(int pid);

    /// <summary>A folder the user picks, or null when they cancel.</summary>
    Task<string?> PickFolderAsync(Window window, string initialFolder);

    /// <summary>
    ///     Before a panel window is opened. Linux gives it its size here: GTK shows a new window before MAUI raises Created,
    ///     and on Wayland the compositor places it (GNOME: centred) at that moment, with the size it has then.
    /// </summary>
    void PreparePanelWindow(Window window, Size size);

    /// <summary>
    ///     Applies the theme to a panel window's frame (no minimize or maximize, Esc closes); called again on theme
    ///     changes.
    /// </summary>
    void StylePanelWindow(Window window, ThemeColors colors);

    /// <summary>Sizes a panel window, centres it on the screen of the tray icon and brings it forward.</summary>
    void ShowPanelWindow(Window window, Size size);

    /// <summary>Shows a panel window for --screenshots, off-screen where the platform allows it.</summary>
    void ShowPanelWindowForCapture(Window window, Size size);

    /// <summary>
    ///     Closes a window the app opened itself (a panel window, a scene the system restored): MAUI's CloseWindow, except on
    ///     macOS, where it left the window on screen, white, and the window is closed like its close button does.
    /// </summary>
    void CloseWindow(Window window);

    /// <summary>
    ///     Registers the global shortcuts in place of the earlier ones. Returns the actions whose shortcut
    ///     could not be registered (another app holds it).
    /// </summary>
    IReadOnlyList<HotkeyAction> RegisterHotkeys(Hotkeys hotkeys);

    /// <summary>
    ///     Waits for the next key combination pressed anywhere and keeps it (and the registered shortcuts)
    ///     from reaching other apps meanwhile. Null when Esc cancels it or shortcuts are not supported.
    /// </summary>
    Task<KeyChord?> RecordHotkeyAsync();

    /// <summary>Stops a <see cref="RecordHotkeyAsync" /> in progress; it returns null.</summary>
    void CancelHotkeyRecording();
}