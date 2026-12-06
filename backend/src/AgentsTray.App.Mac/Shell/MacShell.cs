using AgentsTray.Client;
using AgentsTray.App.Mac.Card;
using AgentsTray.App.Mac.Interop;
using AgentsTray.App.Mac.Panels;
using AgentsTray.App.Mac.Setup;
using AgentsTray.App.Mac.Theme;
using AgentsTray.App.Mac.Tray;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Focus;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Design;
using Foundation;
using Microsoft.Extensions.Logging;
using UIKit;
using UniformTypeIdentifiers;

using static AgentsTray.App.Mac.Interop.ObjC;

namespace AgentsTray.App.Mac.Shell;

/// <summary>
///     macOS (Mac Catalyst): a template icon in the menu bar with an NSMenu, the card as a menu-bar panel under the icon
///     (<see cref="CardWindow" />), the panel windows as Catalyst scenes of their own (<see cref="PanelWindows" />); a
///     menu-bar app has no Dock icon. Focusing a session's tab goes through AppleScript (Terminal.app, iTerm2).
/// </summary>
public sealed class MacShell : IPlatformShell
{
    /// <summary>The history opens in a window of its own, a Catalyst scene like the settings (<see cref="PanelWindows" />).</summary>
    public bool HistoryInWindow => true;

    /// <summary>The settings open in a window of their own, a second Catalyst scene (<see cref="PanelWindows" />).</summary>
    public bool SettingsInWindow => true;

    public bool SupportsHotkeys => false;

    /// <summary>A click on the icon opens the card; its menu comes on a right click.</summary>
    public bool TrayMenuOpensCard => false;

    /// <summary>The panel has no title bar and its top takes clicks like the rest.</summary>
    public bool CaptionFixedOnTop => false;

    public HostOs Os => HostOs.MacOS;

    /// <summary>The copy of the bundle's helper the app installs at its start (<see cref="MacHelperSetup" />).</summary>
    public string CliPath => MacHelperSetup.InstalledPath(AppPaths.Default());

    /// <summary>
    ///     The backend the bundle carries, started from there (only the app starts it, so it needs no path that outlives
    ///     an update); a build without it (Debug, a test build) starts the one beside the installed CLI.
    /// </summary>
    public string BackendPath
    {
        get
        {
            var bundled = Path.Combine(NSBundle.MainBundle.BundlePath, "Contents", "Helpers", BackendExecutable.Name);
            return File.Exists(bundled) ? bundled : BackendExecutable.Beside(CliPath);
        }
    }

    public TrayIconFormat TrayIconFormat => new(TrayPixels, true);

    private const int TrayPixels = 36; // 18 pt at 2x

    private readonly CardWindow _card;
    private readonly ILoggerFactory _loggers;
    private readonly PanelWindows _panels;
    private StatusItem? _status;
    private bool _themeHooked;

    public MacShell(ILoggerFactory loggers)
    {
        _loggers = loggers;
        _card = new CardWindow(() => _status, loggers.CreateLogger<CardWindow>());
        _card.Deactivated += (_, _) => CardDeactivated?.Invoke(this, EventArgs.Empty);
        _panels = new PanelWindows(loggers.CreateLogger<PanelWindows>());
        _panels.Closed += (_, window) => PanelWindowClosed?.Invoke(this, window);
    }

    public void Dispose()
    {
        _card.Dispose();
        _panels.Dispose();
        _status?.Dispose();
        _status = null;
    }

    public event EventHandler? TrayActivated;
    public event EventHandler? TrayMenuRequested;
    public event EventHandler? ThemeChanged;

    /// <summary>Esc while the card is shown (the app delegate's key command, <see cref="OnEscape" />).</summary>
    public event EventHandler? CardDismissed;

    /// <summary>Another app became active while the card was shown (<see cref="CardWindow.Deactivated" />).</summary>
    public event EventHandler? CardDeactivated;

    /// <summary>Esc while a panel window (settings, history) is the key window (<see cref="OnEscape" />).</summary>
    public event EventHandler<Window>? PanelWindowDismissed;

    /// <summary>A panel window was closed by the system (<see cref="PanelWindows.Closed" />).</summary>
    public event EventHandler<Window>? PanelWindowClosed;

    /// <summary>Not raised: no global shortcuts here (Carbon hot keys are untested).</summary>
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

        var light = Application.Current?.RequestedTheme != AppTheme.Dark;
        return new ThemeInfo(light, false, MacAccent.Read(_loggers.CreateLogger(typeof(MacAccent))), light);
    }

    /// <summary>The menu-bar icon, and the helper installed or updated beside it (a real start only, not a screenshot run).</summary>
    public void StartTray()
    {
        MacHelperSetup.Start(AppPaths.Default(), _loggers.CreateLogger(typeof(MacHelperSetup)));
        _status = new StatusItem();
        _status.Activated += (_, _) => TrayActivated?.Invoke(this, EventArgs.Empty);
        _status.MenuRequested += (_, _) => TrayMenuRequested?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateTray(IconBitmap icon, string tooltip)
    {
        _status?.Update(icon, tooltip);
    }

    public void ShowTrayMenu(IReadOnlyList<MenuEntry> menu)
    {
        _status?.ShowMenu(menu);
    }

    public void StyleCard(Window window, ThemeColors colors)
    {
        _card.Style(window);
    }

    public double MaxCardHeight(Window window)
    {
        return _card.MaxHeight(window);
    }

    /// <summary>The menu bar is always at the top of its screen, and the card hangs under the status item.</summary>
    public CardDirection CardDirectionFor(Window window)
    {
        return CardDirection.Downward;
    }

    public void ShowCard(Window window, Size size)
    {
        _card.Show(window, size);
    }

    public void ResizeCard(Window window, Size size)
    {
        _card.Resize(window, size);
    }

    /// <summary>
    ///     Hiding the app with the card would take an open panel window (settings, history) along; the focus stays with
    ///     that window instead.
    /// </summary>
    public void HideCard(Window window)
    {
        _card.Hide(window, !_panels.AnyOpen);
    }

    public void ShowCardForCapture(Window window, Size size)
    {
        ShowCard(window, size);
    }

    public bool FocusSession(int pid)
    {
        return MacSessionFocus.Focus(pid, new ProcessCommandRunner(), Directory.Exists);
    }

    public Task<string?> PickFolderAsync(Window window, string initialFolder)
    {
        var root = window.Native()?.RootViewController;
        if (root is null) return Task.FromResult<string?>(null);

        var result = new TaskCompletionSource<string?>();
        var picker = new UIDocumentPickerViewController([UTTypes.Folder], false)
        {
            DirectoryUrl = NSUrl.FromFilename(initialFolder)
        };
        picker.DidPickDocumentAtUrls += (_, e) => result.TrySetResult(e.Urls.FirstOrDefault()?.Path);
        picker.WasCancelled += (_, _) => result.TrySetResult(null);
        root.PresentViewController(picker, true, null);
        return result.Task;
    }

    public void StylePanelWindow(Window window, ThemeColors colors)
    {
        _panels.Track(window);
    }

    /// <summary>Shows the panel window, and keeps the card out of sight once it is in front (<see cref="CardWindow.KeepHidden" />).</summary>
    public void ShowPanelWindow(Window window, Size size)
    {
        _panels.Show(window, size, () => _card.KeepHidden("panel window shown"));
    }

    /// <summary>The same as <see cref="ShowPanelWindow" />: Catalyst has no off-screen window to capture (like the card).</summary>
    public void ShowPanelWindowForCapture(Window window, Size size)
    {
        _panels.Show(window, size);
    }

    public void CloseWindow(Window window)
    {
        _panels.Close(window);
    }

    /// <summary>Nothing before opening: <see cref="ShowPanelWindow" /> sizes and centres the window once Catalyst made it.</summary>
    public void PreparePanelWindow(Window window, Size size)
    {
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

    /// <summary>
    ///     Esc reached the app delegate: in a panel window (the key window) it goes to that window (settings: a select's list,
    ///     an edit, then the window closes; history: an open menu, then the window closes); in the card it closes its
    ///     innermost panel or hides it (the controller decides).
    /// </summary>
    internal void OnEscape()
    {
        if (_panels.Owning(Send(SharedApp, Sel("keyWindow"))) is { } panelWindow)
            PanelWindowDismissed?.Invoke(this, panelWindow);
        else if (_card.IsShown) CardDismissed?.Invoke(this, EventArgs.Empty);
    }
}
