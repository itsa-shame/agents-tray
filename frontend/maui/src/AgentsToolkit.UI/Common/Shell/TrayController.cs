using AgentsToolkit.Client;
using AgentsToolkit.Core.Instance;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.UI.Common.Hosting;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Components.Card;
using AgentsToolkit.UI.Components.Card.ViewModels;
using AgentsToolkit.UI.Components.Menus;
using AgentsToolkit.UI.Components.Settings.Models;
using AgentsToolkit.UI.Design;
using AgentsToolkit.UI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.UI.Common.Shell;

/// <summary>
///     Runs the tray app: one card window (hidden until the tray icon is clicked), a refresh every 10 s
///     (2 s while the card is open) on a background thread, the tray icon and its menu, theme changes.
/// </summary>
public sealed partial class TrayController : ICardHost
{
    public HostOs Os => _shell.Os;

    public ThemeColors Colors { get; private set; }

    public Window? CardWindow { get; private set; }

    public Window? PickerOwner => _settingsWindow ?? CardWindow;

    /// <summary>Whether the first refresh has been applied, so the card and the menus show the machine as it is.</summary>
    public bool HasSnapshot => _last is not null;

    /// <summary>What the tray icon shows now (the sessions its badge counts); null before the tray started.</summary>
    public TrayIconState? IconState => _iconState;

    private static readonly TimeSpan OpenRefresh = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ClosedRefresh = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan StartupShowDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>The recent folders the tray menu offers.</summary>
    private const int TrayMenuFolders = 8;

    private readonly AgentActions _actions;
    private readonly IBackend _backend;
    private readonly ILogger<TrayController> _logger;
    private readonly StartupOptions _options;
    private readonly IPlatformShell _shell;
    private readonly IBackendState _state;
    private readonly CardViewModel _viewModel;
    private bool _cardVisible;
    private bool _exiting;
    private DateTime _hiddenAtUtc = DateTime.MinValue;
    private int _holds;
    private TrayIconState? _iconState;
    private SessionsSnapshot? _last;
    private CardPage? _page;
    private bool _refreshing;
    private ThemeInfo _theme;
    private IDispatcherTimer? _timer;

    public TrayController(IPlatformShell shell, IBackend backend, IDialogs dialogs, ILoggerFactory loggers)
    {
        _shell = shell;
        _logger = loggers.CreateLogger<TrayController>();
        _options = Startup.Options;
        _backend = backend;
        _state = backend.State;
        _actions = new AgentActions(shell, backend, this, dialogs, loggers)
            { InstalledAgents = () => _last?.Installed ?? AgentKinds.All };
        backend.Launch.ScriptFailed += (_, failure) => _actions.TellScriptFailure(failure);
        _viewModel = new CardViewModel(_actions, _state.Texts, !shell.HistoryInWindow, !shell.SettingsInWindow,
            TerminalSettingOf(shell.Os), shell.SupportsHotkeys)
        {
            CaptionFixedOnTop = shell.CaptionFixedOnTop
        };
        _theme = shell.ReadTheme();
        Colors = Palette.For(_theme.LightApps, _theme.Transparency, _theme.Accent);
    }

    public Page DialogPage()
    {
        return _settingsActive && _settingsPage is { } settings ? settings : ShowCardForDialog();
    }

    public Page ShowCardForDialog()
    {
        if (!_cardVisible) ShowCard();

        return _page!;
    }

    public IDisposable HoldOpen()
    {
        _holds++;
        return new Hold(() => _holds--);
    }

    /// <summary>A window the app does not keep (a scene the system restored) closes the platform's way.</summary>
    public void CloseWindow(Window window)
    {
        _shell.CloseWindow(window);
    }

    public Window CreateWindow()
    {
        _page = new CardPage(_viewModel);
        _page.Surface.SizeChanged += (_, _) => CheckHeightLater();
        CardWindow = new Window(_page) { Title = _state.Texts.AppTitle, Width = CardPage.CardWidth, Height = 480 };
        CardWindow.Created += (_, _) => OnCreated();
        CardWindow.Activated += (_, _) => OnActivated();
        CardWindow.Deactivated += (_, _) => OnDeactivated();
        _viewModel.AddingChanged += (_, _) => ResizeLater();
        _viewModel.SearchingChanged += (_, _) => OnSearchingChanged();
        _viewModel.SearchShownAgain += (_, _) =>
        {
            if (_historyWindow is not null) OpenHistoryWindow();
        };
        _viewModel.SettingsOpenChanged += (_, _) => OnSettingsOpenChanged();
        _viewModel.SettingsRequested += (_, _) => ShowSettings();
        _viewModel.InstallationsRequested += (_, _) => ShowSettingsPage(SettingsPageId.Versions);
        _viewModel.AddMenuRequested += async (_, _) => await ShowAddMenuAsync();
        _viewModel.ViewMenuRequested += async (_, _) => await ShowCardMenuAsync(
            TrayMenus.SubscriptionViews(_state.Texts, _viewModel.TileMode, _viewModel.ChooseView,
                _viewModel.HiddenTileCount, _viewModel.ShowAllTiles,
                ShowTileSettings));
        _viewModel.Search.TabMenuRequested += async (_, folder) => await ShowCardMenuAsync(
            TrayMenus.HistoryTab(_state.Texts, _viewModel.Search.IsPinned(folder),
                () => _actions.SetHistoryFolders(_state.Config.History.IsPinned(folder)
                    ? _state.Config.History.Unpin(folder)
                    : _state.Config.History.Pin(folder)),
                () => _actions.SetHistoryFolders(_state.Config.History.Hide(folder)),
                () => ShowSettingsPage(SettingsPageId.History)),
            _historyWindow);
        _viewModel.TileMenuRequested += async (_, id) => await ShowCardMenuAsync(
            TrayMenus.Tile(_state.Texts, _viewModel.LookOf(id), () => _viewModel.HideTile(id),
                color => _viewModel.SetTileColor(id, color),
                ShowTileSettings, TileConfigMenu(id)));
        _viewModel.ConfigMenuRequested += async (_, id) => await ShowCardMenuAsync(TileConfigMenu(id));
        _viewModel.FoldersMenuRequested += async (_, _) => await ShowFoldersMenuAsync();
        return CardWindow;
    }

    public void ShowCard()
    {
        if (CardWindow is null || _page is null) return;

        _cardVisible = true;
        // Before the size: the order of the sections follows the tray's side of the screen, which may have changed.
        _viewModel.Direction = _shell.CardDirectionFor(CardWindow);
        _shell.ShowCard(CardWindow, CardSize());
        SetRefreshInterval(OpenRefresh);

        _ = RefreshAsync();
    }

    public void HideCard()
    {
        if (!_cardVisible || CardWindow is null) return;

        _cardVisible = false;
        _hiddenAtUtc = DateTime.UtcNow;
        _page?.Menus.Dismiss();
        if (_viewModel.SearchInCard) _viewModel.CloseSearch();

        _shell.HideCard(CardWindow);
        SetRefreshInterval(ClosedRefresh);
    }

    public void Exit()
    {
        if (_exiting) return;

        _exiting = true;
        _logger.LogInformation("exit");
        _timer?.Stop();
        _shell.Dispose();
        Startup.Release();
        // The backend goes with the tray (it would end by itself a few seconds after its last client).
        if (_backend is RemoteBackend remote) ShutDown(remote);
        Application.Current?.Quit();
    }

    private void ShutDown(RemoteBackend backend)
    {
        try
        {
            if (!Task.Run(() => backend.ShutdownAsync(AppServices.ShutdownWait)).Wait(AppServices.ShutdownWait * 2))
                _logger.LogWarning("exit: the backend did not let go in time");
        }
        catch (AggregateException error)
        {
            _logger.LogError(error, "exit: could not tell the backend");
        }
    }

    /// <summary>Windows Terminal's window-or-tab choice on Windows, the emulator on Linux; macOS always opens Terminal.</summary>
    private static TerminalSetting TerminalSettingOf(HostOs os)
    {
        return os switch
        {
            HostOs.Windows => TerminalSetting.WindowsTerminal,
            HostOs.Linux => TerminalSetting.Emulator,
            _ => TerminalSetting.None
        };
    }

    private void OnCreated()
    {
        ApplyTheme();
        if (_options.IsScreenshotRun)
        {
            _ = RunScreenshotsAsync();
            return;
        }

        _shell.TrayActivated += (_, _) => ToggleCard();
        _shell.CardDeactivated += (_, _) => OnDeactivated();
        _shell.PanelWindowDismissed += (_, window) => OnPanelWindowDismissed(window);
        _shell.PanelWindowClosed += (_, window) => OnPanelWindowClosed(window);
        _shell.HotkeyPressed += (_, action) => OnHotkey(action);
        _shell.TrayMenuRequested += (_, _) => _ = ShowTrayMenuAsync();
        _shell.ThemeChanged += (_, _) =>
        {
            ApplyTheme();
            UpdateTrayIcon(true);
        };
        _shell.CardDismissed += (_, _) =>
        {
            // An open menu takes the Esc first: back out of a submenu, else close it.
            if (_page?.Menus.Back() == true) return;

            if (_viewModel.Adding)
            {
                _viewModel.CloseAdd();
            }
            else if (_viewModel.ShowSearchPanel)
            {
                _viewModel.CloseSearch();
            }
            else if (_viewModel.ShowSettingsPanel)
            {
                if (!_viewModel.Settings.CancelEditing()) _viewModel.CloseSettings();
            }
            else
            {
                HideCard();
            }
        };
        var dispatcher = CardWindow!.Dispatcher;
        // The backend publishes a change on the thread that made it, which a remote backend's will not be.
        _state.Changed += (_, _) =>
        {
            if (dispatcher.IsDispatchRequired)
                dispatcher.Dispatch(() => _ = OnStateChangedAsync());
            else
                _ = OnStateChangedAsync();
        };
        Startup.OnMessage(message => dispatcher.Dispatch(() =>
        {
            if (message == InstanceMessage.Exit)
                Exit();
            else
                ShowCard();
        }));

        _shell.StartTray();
        ApplyHotkeys();
        UpdateTrayIcon(true);
        _timer = dispatcher.CreateTimer();
        _timer.Interval = ClosedRefresh;
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
        _logger.LogInformation("started on {Os}", _shell.Os);
        if (_options.ShowCard)
            // After the new window's first activation and deactivation have passed: shown at once, the card was hidden
            // again by the start's own Deactivated on Linux (a start with --show logged its place and showed nothing).
            dispatcher.DispatchDelayed(StartupShowDelay, ShowCard);
    }

    /// <summary>The platform shows a new window when the app starts; the tray app keeps it hidden until asked.</summary>
    private void OnActivated()
    {
        if (!_cardVisible && !_options.IsScreenshotRun && CardWindow is not null) _shell.HideCard(CardWindow);
    }

    private void OnDeactivated()
    {
        if (_cardVisible && _holds == 0 && !_viewModel.Adding && !_options.IsScreenshotRun)
        {
            _logger.LogInformation("card: hidden, it lost the focus");
            HideCard();
        }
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
    ///     A new refresh interval from now: a running timer on Windows keeps the tick it already planned with the old
    ///     interval, so an opened card waited up to the closed card's 10 s for its first update; it is restarted instead.
    /// </summary>
    private void SetRefreshInterval(TimeSpan interval)
    {
        if (_timer is null || _exiting) return;

        _timer.Stop();
        _timer.Interval = interval;
        _timer.Start();
    }

    /// <summary>The settings or subscriptions changed: the card and the tray show them, the shortcuts follow.</summary>
    private async Task OnStateChangedAsync()
    {
        if (_last is not null) _viewModel.Apply(_last, _state);

        UpdateTrayIcon(true);
        ApplyHotkeys();
        ApplyWindowTitles();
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
            _viewModel.Apply(snapshot, _state);
            UpdateTrayIcon(false);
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
        var state = new TrayIconState(format.Size, sessions.Count, sessions.Count(s => s.Working), _theme.LightPanel,
            accent, format.Template);
        if (!force && state == _iconState) return;

        _shell.UpdateTray(TrayIconRaster.Render(state), _state.Texts.Tooltip(state.Sessions, state.Working));
        _iconState = state;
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
            ShowAddAccount, ShowSettings, Exit,
            _shell.TrayMenuOpensCard ? ShowCard : null));
    }

    /// <summary>The agents to add a subscription for.</summary>
    private Task ShowAddMenuAsync()
    {
        return ShowCardMenuAsync(
            TrayMenus.AddSubscription(_last?.Installed ?? AgentKinds.All, _last?.SignedIn ?? [AgentKind.Claude],
                () => _viewModel.StartAddCommand.Execute(null), ShowAddFolder, _actions.SignIn));
    }

    /// <summary>"Tile settings…" in the view menu and a tile's menu: the settings on their tiles page.</summary>
    private void ShowTileSettings()
    {
        ShowSettingsPage(SettingsPageId.Tiles);
    }

    /// <summary>The settings opened (or brought forward) on <paramref name="page" />.</summary>
    private void ShowSettingsPage(SettingsPageId page)
    {
        ShowSettings();
        _viewModel.Settings.ShowPage(page);
    }

    /// <summary>A Codex or Antigravity subscription's form lives in the settings (agents page).</summary>
    private void ShowAddFolder(AgentKind agent)
    {
        ShowSettings();
        _viewModel.Settings.BeginAddFolder(agent);
    }

    /// <summary>The arrow next to "New agent": the folders to start the selected tile's agent in.</summary>
    private Task ShowFoldersMenuAsync()
    {
        if (_viewModel.SelectedTile is not { } tile) return Task.CompletedTask;

        var menu = TrayMenus.Folders(_state.Config, _viewModel.RecentFolders, _state.Texts,
            new FolderMenuActions(folder => _actions.NewAgent(tile, folder), () => _ = _actions.ChooseFolderAsync(tile),
                _actions.PinFolder,
                () => _ = _actions.ChoosePinnedFolderAsync())
            {
                Configurations = TileConfigMenu(tile.Id)
            });
        return ShowCardMenuAsync(menu);
    }

    /// <summary>A tile's "Configuration" entries: its own choice of its agent's configurations, saved at once.</summary>
    private IReadOnlyList<MenuEntry> TileConfigMenu(string id)
    {
        var agent = _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Row.Agent ?? AgentKind.Claude;
        return TrayMenus.TileConfig(_state.Texts, _state.Config.LaunchConfigs.For(agent), id,
            choice => _actions.SetSubscriptionConfig(agent, id, choice),
            () => ShowSettingsPage(SettingsPageId.Configurations));
    }

    /// <summary>
    ///     One of the card's menus at the pointer, drawn by the app the same on every system (<see cref="MenuLayer" />): in
    ///     the history window for its tabs, else in the card. The chosen command runs once the menu has closed. Unlike a
    ///     native menu it lives inside the card, so a click on another app hides the card with the menu.
    /// </summary>
    /// <param name="owner">The window the menu belongs to (the history window for its tabs); null = the card.</param>
    private async Task ShowCardMenuAsync(IReadOnlyList<MenuEntry> menu, Window? owner = null)
    {
        var host = owner is not null && ReferenceEquals(owner, _historyWindow) ? (IMenuHost?)_historyPage : _page;
        if (host is not null && await host.Menus.ShowAsync(menu) is { } chosen) chosen.Run();
    }

    private void ShowAddAccount()
    {
        ShowCard();
        _viewModel.StartAddCommand.Execute(null);
    }

    private void ApplyTheme()
    {
        ApplyColors(_shell.ReadTheme());
    }

    /// <summary>A language change renames the open windows (their titles are set when they open).</summary>
    private void ApplyWindowTitles()
    {
        var texts = _state.Texts;
        CardWindow?.Title = texts.AppTitle;
        PanelTitleBars.Rename(_settingsWindow, texts.Settings);
        PanelTitleBars.Rename(_historyWindow, texts.SearchSessions);
    }

    private void ApplyColors(ThemeInfo theme)
    {
        _theme = theme;
        Colors = Palette.For(theme.LightApps, theme.Transparency, theme.Accent);
        if (Application.Current is { } app)
        {
            ThemeResources.Apply(app.Resources, Colors);
            app.UserAppTheme = theme.LightApps ? AppTheme.Light : AppTheme.Dark;
        }

        if (CardWindow is not null) _shell.StyleCard(CardWindow, Colors);

        if (_historyWindow is not null) _shell.StylePanelWindow(_historyWindow, Colors);

        if (_settingsWindow is not null) _shell.StylePanelWindow(_settingsWindow, Colors);

        PanelTitleBars.Recolor(_historyWindow, Colors);
        PanelTitleBars.Recolor(_settingsWindow, Colors);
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