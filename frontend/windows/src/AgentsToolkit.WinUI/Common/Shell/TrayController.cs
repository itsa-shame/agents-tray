using AgentsToolkit.Client;
using AgentsToolkit.Core.Instance;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Components.Card;
using AgentsToolkit.WinUI.Components.Card.ViewModels;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Resources;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Platform.Card;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     Runs the tray app: one card window (hidden until the tray icon is clicked), a refresh every 10 s (3 s while an
///     agent works or waits for the user, 2 s while the card is open), the tray icon and its menu, theme changes, global
///     shortcuts.
/// </summary>
internal sealed partial class TrayController : ICardHost, ITrayState
{
    private static readonly TimeSpan OpenRefresh = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ClosedRefresh = TimeSpan.FromSeconds(10);

    /// <summary>While an agent works or waits: the tray icon shows a question soon after it was asked.</summary>
    private static readonly TimeSpan ActiveRefresh = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(400);

    /// <summary>The recent folders the tray menu offers.</summary>
    private const int TrayMenuFolders = 8;

    private const double MinCardHeight = 160;

    private readonly AgentActions _actions;
    private readonly IBackend _backend;
    private readonly Action _exitApp;
    private readonly ILogger<TrayController> _logger;
    private readonly StartupOptions _options;
    private readonly IPlatformShell _shell;
    private readonly Func<MonitorArea> _trayArea;
    private readonly IBackendState _state;
    private readonly CardViewModel _viewModel;
    private CardWindow? _card;
    private bool _cardVisible;
    private bool _exiting;
    private FinishedTurns _finished = FinishedTurns.None;
    private DateTime _hiddenAtUtc = DateTime.MinValue;
    private int _holds;
    private readonly TrayIconPlayer _icon;
    private SessionsSnapshot? _last;
    private bool _refreshing;
    private Hotkeys? _registeredHotkeys;
    private ThemeInfo _theme;
    private DispatcherQueueTimer? _timer;
    private CardView? _view;

    public TrayController(IPlatformShell shell, Func<MonitorArea> trayArea, IBackend backend, IDialogs dialogs,
        ILoggerFactory loggers, Action exitApp)
    {
        _shell = shell;
        _trayArea = trayArea;
        _exitApp = exitApp;
        _logger = loggers.CreateLogger<TrayController>();
        _options = Startup.Options;
        _backend = backend;
        _state = backend.State;
        Dispatcher = DispatcherQueue.GetForCurrentThread();
        _icon = new TrayIconPlayer(shell, Dispatcher);
        _actions = new AgentActions(shell, backend, this, dialogs, loggers)
            { InstalledAgents = () => _last?.Installed ?? AgentKinds.All };
        backend.Launch.ScriptFailed += (_, failure) => _actions.TellScriptFailure(failure);
        // The history and the settings open in windows of their own; the card's top is its caption (docs/traps.md).
        _viewModel = new CardViewModel(_actions, _state.Texts, false, false, TerminalSetting.WindowsTerminal, true)
        {
            CaptionFixedOnTop = true
        };
        _theme = shell.ReadTheme();
        Colors = Palette.For(_theme.LightApps, _theme.Transparency, _theme.Accent);
    }

    public ThemeColors Colors { get; private set; }

    /// <summary>Whether the first refresh has been applied, so the card and the menus show the machine as it is.</summary>
    public bool HasSnapshot => _last is not null;

    /// <summary>What the tray icon shows now (the sessions its badge counts); null before the tray started.</summary>
    public TrayIconState? IconState => _icon.Shown;

    public DispatcherQueue Dispatcher { get; }

    /// <summary>
    ///     A picker belongs to the Add machine or Add subscription window while it is the active one (a new server's key
    ///     file), else to the settings window while it is open, else to the card.
    /// </summary>
    public Window? PickerOwner => _addMachineWindow is { IsActive: true } add ? add
        : _addSubscriptionWindow is { IsActive: true } subscription ? subscription
        : _settingsWindow ?? (Window?)_card;

    /// <summary>The card showed or hid (<c>card-shown</c>, <c>card-hidden</c>): the test engine journals it.</summary>
    public event EventHandler<string>? WindowEvent;

    public XamlRoot ShowCardForDialog()
    {
        if (!_cardVisible) ShowCard();

        return _view!.XamlRoot;
    }

    public XamlRoot DialogRoot()
    {
        return MemoryDialogRoot() ?? SettingsDialogRoot() ?? ShowCardForDialog();
    }

    public IDisposable HoldOpen()
    {
        _holds++;
        return new Hold(() => _holds--);
    }

    /// <summary>Builds the card (hidden), starts the tray icon, the refresh and the shortcuts.</summary>
    public void Start()
    {
        ApplyColors(_theme);
        _view = new CardView(_viewModel);
        // ApplyColors ran before the view existed: WinUI's own controls (text boxes, menus, tooltips) follow the theme too.
        _view.ApplyTheme(_theme.LightApps);
        _card = new CardWindow(_view, _trayArea, _state.Texts.AppTitle);
        OpenWindows.Register("card", _card);
        _card.Style(Colors);
        _card.Deactivated += (_, _) => OnDeactivated();
        _card.Dismissed += (_, _) => OnDismissed();
        WireCard();
        WireHistory();
        WireSettings();
        WireLaunchMethods();
        WireMachines();
        WireMemory();
        if (_options.IsScreenshotRun)
        {
            // No tray, no shortcuts, no refresh: the run renders the windows off-screen and quits.
            _ = RunScreenshotsAsync();
            return;
        }

        _shell.TrayActivated += (_, _) => ToggleCard();
        _shell.HotkeyPressed += (_, action) => OnHotkey(action);
        _shell.TrayMenuRequested += (_, _) => _ = ShowTrayMenuAsync();
        _shell.ThemeChanged += (_, _) =>
        {
            ApplyColors(_shell.ReadTheme());
            UpdateTrayIcon(true);
        };
        // The backend publishes a change on the thread that made it.
        _state.Changed += (_, _) => Dispatcher.TryEnqueue(() => _ = OnStateChangedAsync());
        Startup.OnMessage(message => Dispatcher.TryEnqueue(() =>
        {
            if (message == InstanceMessage.Exit)
                Exit();
            else
                ShowCard();
        }));

        _shell.StartTray();
        ApplyHotkeys();
        UpdateTrayIcon(true);
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = ClosedRefresh;
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
        _ = RefreshLaunchAppsAsync();
        _logger.LogInformation("started");
        if (_options.ShowCard) ShowCard();
    }

    public void ShowCard()
    {
        if (_card is null || _view is null) return;

        _cardVisible = true;
        // Before the size: the order of the sections follows the tray's side of the screen, which may have changed.
        _viewModel.Direction = _card.Direction();
        _card.Show(CardSize());
        WindowEvent?.Invoke(this, "card-shown");
        AdjustRefresh();
        _ = RefreshAsync();
        _ = RefreshLaunchAppsAsync();
    }

    public void HideCard()
    {
        if (!_cardVisible || _card is null) return;

        _cardVisible = false;
        _hiddenAtUtc = DateTime.UtcNow;
        _card.Hide();
        WindowEvent?.Invoke(this, "card-hidden");
        AdjustRefresh();
    }

    public void Exit()
    {
        if (_exiting) return;

        _exiting = true;
        _logger.LogInformation("exit");
        _timer?.Stop();
        _icon.Stop();
        _shell.Dispose();
        Startup.Release();
        // The backend goes with the tray (it would end by itself a few seconds after its last client).
        if (_backend is RemoteBackend remote) ShutDown(remote);
        _card?.Close();
        _exitApp();
    }

    private void ShutDown(RemoteBackend backend)
    {
        try
        {
            if (!Task.Run(() => backend.ShutdownAsync(App.ShutdownWait)).Wait(App.ShutdownWait * 2))
                _logger.LogWarning("exit: the backend did not let go in time");
        }
        catch (AggregateException error)
        {
            _logger.LogError(error, "exit: could not tell the backend");
        }
    }

    private void OnDeactivated()
    {
        if (_cardVisible && _holds == 0 && !_options.IsScreenshotRun)
        {
            _logger.LogInformation("card: hidden, it lost the focus");
            HideCard();
        }
    }

    /// <summary>Esc hides the card.</summary>
    private void OnDismissed()
    {
        HideCard();
    }

    private void ToggleCard()
    {
        if (_cardVisible)
            HideCard();
        else if (DateTime.UtcNow - _hiddenAtUtc > ReopenGuard)
            // A click on the icon first takes the focus from the card, which hides it; that click must not reopen it.
            ShowCard();
    }

    /// <summary>
    ///     How often to scan now: often while the card is open or the Add subscription window waits for a scan (an install,
    ///     a sign-in), less while agents work or wait, else seldom. A new interval counts from now: an opened card must not
    ///     wait for the closed card's next tick.
    /// </summary>
    private void AdjustRefresh()
    {
        if (_timer is null || _exiting) return;

        var interval = _cardVisible || _addSubscriptionWindow is not null ? OpenRefresh
            : _last?.Sessions.Any(s => s.Status is SessionStatus.Busy or SessionStatus.Waiting) == true ? ActiveRefresh
            : ClosedRefresh;
        if (_timer.Interval == interval) return;

        _timer.Stop();
        _timer.Interval = interval;
        _timer.Start();
    }

    /// <summary>The settings or subscriptions changed: the card and the tray show them, the shortcuts follow.</summary>
    private async Task OnStateChangedAsync()
    {
        if (_last is not null) _viewModel.Apply(_last, _state);

        ShowFactsToAddSubscription();
        UpdateTrayIcon(true);
        ApplyHotkeys();
        if (_card is not null) _card.Title = _state.Texts.AppTitle;
        if (_historyWindow is not null) _historyWindow.Title = _state.Texts.SearchSessions;
        RenameSettingsWindow();
        RetextMachineWindows();
        RetextAddSubscription();
        RetextMemoryBrowser();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || _exiting) return;

        _refreshing = true;
        try
        {
            var snapshot = await _backend.Sessions.ScanAsync(new SessionsQuery(_cardVisible,
                CardViewModel.RecentSessionCount, CardViewModel.RecentFolderCount));
            _last = snapshot;
            _finished = _finished.Next(snapshot.Sessions, _cardVisible);
            _viewModel.Apply(snapshot, _state);
            ShowFactsToAddSubscription();
            UpdateTrayIcon(false);
            AdjustRefresh();
            ResizeLater();
        }
        catch (Exception error) when (error is BackendException or InvalidOperationException)
        {
            _logger.LogError(error, "refresh failed");
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void UpdateTrayIcon(bool force)
    {
        var format = _shell.TrayIconFormat;
        var sessions = _last?.Sessions ?? [];
        var accent = Palette.Shade(Colors.AccentBase, _theme.LightPanel ? -0.10 : 0.40);
        var facts = new TrayIconState(format.Size, sessions.Count, sessions.Count(s => s.Working), _theme.LightPanel,
            accent, format.Template)
        {
            Waiting = sessions.Count(s => s.Status == SessionStatus.Waiting),
            Finished = _finished.Count
        };
        _icon.Show(facts, _state.Texts.Tooltip(facts.Sessions, facts.Working, facts.Waiting, facts.Finished),
            _theme.Animations, force);
    }

    /// <summary>The tray menu with the folders Claude Code was used in last, read when it opens.</summary>
    private async Task ShowTrayMenuAsync()
    {
        IReadOnlyList<string> folders;
        try
        {
            folders = await _backend.Sessions.RecentFoldersAsync(TrayMenuFolders);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "tray menu: could not read the recent folders");
            folders = [];
        }

        _shell.ShowTrayMenu(TrayMenus.Build(_state, folders, _last?.Installed ?? [AgentKind.Claude], _actions,
            OpenAddSubscriptionWindow, ShowSettings, Exit, null));
    }

    /// <summary>The card's height: what its content wants at its width, within the screen.</summary>
    private Size CardSize()
    {
        var max = Math.Max(MinCardHeight, _card!.MaxCardHeight());
        return new Size(CardView.CardWidth, Math.Clamp(_view!.DesiredHeight(), MinCardHeight, max));
    }

    private void ResizeLater()
    {
        Dispatcher.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if (_cardVisible && _card is not null) _card.Resize(CardSize());
        });
    }

    private void ApplyColors(ThemeInfo theme)
    {
        _theme = theme;
        Colors = Palette.For(theme.LightApps, theme.Transparency, theme.Accent);
        ThemeResources.Apply(Application.Current.Resources, Colors);
        _view?.ApplyTheme(theme.LightApps);
        _card?.Style(Colors);
        _historyWindow?.Style(Colors);
        _historyView?.RequestedTheme = _view?.RequestedTheme ?? Microsoft.UI.Xaml.ElementTheme.Default;
        RestyleSettingsWindow();
        RestyleMemoryBrowser();
    }

    private sealed class Hold(Action release) : IDisposable
    {
        private Action? _release = release;

        public void Dispose()
        {
            _release?.Invoke();
            _release = null;
        }
    }
}
