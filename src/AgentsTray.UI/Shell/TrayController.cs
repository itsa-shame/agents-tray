using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Design;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;
using AgentsTray.UI.Card;
using AgentsTray.UI.Controls;
using AgentsTray.UI.Design;
using AgentsTray.UI.Hosting;
using AgentsTray.UI.Platform;

namespace AgentsTray.UI.Shell;

/// <summary>
/// Runs the tray app: one card window (hidden until the tray icon is clicked), a refresh every 10 s
/// (2 s while the card is open) on a background thread, the tray icon and its menu, theme changes.
/// </summary>
public sealed partial class TrayController : ICardHost
{
    private static readonly TimeSpan OpenRefresh = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ClosedRefresh = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan StartupShowDelay = TimeSpan.FromMilliseconds(500);

    private readonly IPlatformShell _shell;
    private readonly FileLog _log;
    private readonly StartupOptions _options;
    private readonly AppState _state;
    private readonly ICardDataSource _data;
    private readonly AgentActions _actions;
    private readonly CardViewModel _viewModel;
    private CardPage? _page;
    private Window? _window;
    private IDispatcherTimer? _timer;
    private CardSnapshot? _last;
    private TrayIconState? _iconState;
    private ThemeInfo _theme;
    private ThemeColors _colors;
    private bool _refreshing;
    private bool _cardVisible;
    private bool _exiting;
    private int _holds;
    private DateTime _hiddenAtUtc = DateTime.MinValue;

    public TrayController(IPlatformShell shell, FileLog log)
    {
        _shell = shell;
        _log = log;
        _options = Startup.Options;
        (_state, _data) = _options.IsScreenshotRun ? Demo(shell.Os) : Live(shell.Os, log, () => _actions?.LastVersions);
        _actions = new AgentActions(_state, shell, this, log) { InstalledAgents = () => _last?.Agents ?? AgentKinds.All };
        if (_data is DemoData demo)
        {
            _actions.UseDemoVersions(DemoVersions.Snapshot(shell.Os, demo.Home), agent => DemoVersions.Feed(agent, DateTimeOffset.UtcNow));
        }
        _viewModel = new CardViewModel(_actions, _state.Texts, searchInCard: !shell.HistoryInWindow, settingsInCard: !shell.SettingsInWindow,
            windowsTerminal: shell.Os == HostOs.Windows, showHotkeys: shell.SupportsHotkeys)
        {
            CaptionFixedOnTop = shell.CaptionFixedOnTop,
        };
        _theme = shell.ReadTheme();
        _colors = Palette.For(_theme.LightApps, _theme.Transparency, _theme.Accent);
    }

    public HostOs Os => _shell.Os;

    public ThemeColors Colors => _colors;

    public Window? CardWindow => _window;

    public Window? PickerOwner => _settingsWindow ?? _window;

    /// <summary>A window the app does not keep (a scene the system restored) closes the platform's way.</summary>
    public void CloseWindow(Window window) => _shell.CloseWindow(window);

    public Window CreateWindow()
    {
        _page = new CardPage(_viewModel);
        _page.Surface.SizeChanged += (_, _) => CheckHeightLater();
        _window = new Window(_page) { Title = _state.Texts.AppTitle, Width = CardPage.CardWidth, Height = 480 };
        _window.Created += (_, _) => OnCreated();
        _window.Activated += (_, _) => OnActivated();
        _window.Deactivated += (_, _) => OnDeactivated();
        _viewModel.AddingChanged += (_, _) => ResizeLater();
        _viewModel.SearchingChanged += (_, _) => OnSearchingChanged();
        _viewModel.SearchShownAgain += (_, _) =>
        {
            if (_historyWindow is not null)
            {
                OpenHistoryWindow();
            }
        };
        _viewModel.SettingsOpenChanged += (_, _) => OnSettingsOpenChanged();
        _viewModel.SettingsRequested += (_, _) => ShowSettings();
        _viewModel.InstallationsRequested += (_, _) => ShowSettingsPage(SettingsPageId.Versions);
        _viewModel.AddMenuRequested += async (_, _) => await ShowAddMenuAsync();
        _viewModel.ViewMenuRequested += async (_, _) => await ShowCardMenuAsync(
            TrayMenus.SubscriptionViews(_state.Texts, _viewModel.TileMode, _viewModel.ChooseView, _viewModel.HiddenTileCount, _viewModel.ShowAllTiles,
                ShowTileSettings));
        _viewModel.Search.TabMenuRequested += async (_, folder) => await ShowCardMenuAsync(
            TrayMenus.HistoryTab(_state.Texts, _viewModel.Search.IsPinned(folder),
                () => _actions.SetHistoryFolders(_state.Config.History.IsPinned(folder) ? _state.Config.History.Unpin(folder) : _state.Config.History.Pin(folder)),
                () => _actions.SetHistoryFolders(_state.Config.History.Hide(folder)),
                () => ShowSettingsPage(SettingsPageId.History)),
            _historyWindow);
        _viewModel.TileMenuRequested += async (_, id) => await ShowCardMenuAsync(
            TrayMenus.Tile(_state.Texts, _viewModel.LookOf(id), () => _viewModel.HideTile(id), color => _viewModel.SetTileColor(id, color),
                ShowTileSettings, TileConfigMenu(id)));
        _viewModel.ConfigMenuRequested += async (_, id) => await ShowCardMenuAsync(TileConfigMenu(id));
        _viewModel.FoldersMenuRequested += async (_, _) => await ShowFoldersMenuAsync();
        return _window;
    }

    public void ShowCard()
    {
        if (_window is null || _page is null)
        {
            return;
        }

        _cardVisible = true;
        // Before the size: the order of the sections follows the tray's side of the screen, which may have changed.
        _viewModel.Direction = _shell.CardDirectionFor(_window);
        _shell.ShowCard(_window, CardSize());
        if (_timer is not null)
        {
            _timer.Interval = OpenRefresh;
        }

        _ = RefreshAsync();
    }

    public void HideCard()
    {
        if (!_cardVisible || _window is null)
        {
            return;
        }

        _cardVisible = false;
        _hiddenAtUtc = DateTime.UtcNow;
        _page?.Menus.Dismiss();
        if (_viewModel.SearchInCard)
        {
            _viewModel.CloseSearch();
        }

        _shell.HideCard(_window);
        if (_timer is not null)
        {
            _timer.Interval = ClosedRefresh;
        }
    }

    public Page DialogPage() => _settingsActive && _settingsPage is { } settings ? settings : ShowCardForDialog();

    public Page ShowCardForDialog()
    {
        if (!_cardVisible)
        {
            ShowCard();
        }

        return _page!;
    }

    public IDisposable HoldOpen()
    {
        _holds++;
        return new Hold(() => _holds--);
    }

    public void Exit()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _log.Info("exit");
        _timer?.Stop();
        _shell.Dispose();
        Startup.Release();
        Application.Current?.Quit();
    }

    private static (AppState, ICardDataSource) Demo(HostOs os)
    {
        var demo = new DemoData(os, DateTimeOffset.UtcNow);
        return (demo.State(Language.En), demo);
    }

    /// <param name="scanned">The newest install scan: an agent it found counts as installed too.</param>
    private static (AppState, ICardDataSource) Live(HostOs os, FileLog log, Func<VersionsSnapshot?> scanned)
    {
        var paths = AppPaths.Default();
        var config = new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(Host.HomeDirectory()));
        AppState state;
        try
        {
            state = new AppState(paths, config, new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Answering "no subscriptions" and saving later would wipe them: keep this run read-only.
            log.Error("accounts: could not read, changes will not be saved", error);
            state = new AppState(paths, config, AccountsState.Initial(DateTimeOffset.UtcNow), persist: false);
        }

        // The subscription folders follow the subscriptions as they change (read on the loader's background thread; the state is immutable).
        var codex = CodexPaths.Default();
        var antigravity = AntigravityPaths.Default();
        var defaults = OtherAgentSources.Default(os);
        var others = defaults with
        {
            IsInstalled = kind => defaults.IsInstalled(kind) || scanned()?.For(kind).IsEmpty == false,
            CodexHomes = () => CodexHomes.For(state.Accounts, codex, paths),
            AntigravityHomes = () => AntigravityHomes.For(state.Accounts, antigravity, paths),
        };
        return (state, new CardDataLoader(ClaudePaths.Default(), paths, ProcessProbes.For(os), log, others: others));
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
        _shell.TrayMenuRequested += (_, _) => ShowTrayMenu();
        _shell.ThemeChanged += (_, _) =>
        {
            ApplyTheme();
            UpdateTrayIcon(force: true);
        };
        _shell.CardDismissed += (_, _) =>
        {
            // An open menu takes the Esc first: back out of a submenu, else close it.
            if (_page?.Menus.Back() == true)
            {
                return;
            }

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
                if (!_viewModel.Settings.CancelEditing())
                {
                    _viewModel.CloseSettings();
                }
            }
            else
            {
                HideCard();
            }
        };
        _state.Changed += async (_, _) =>
        {
            if (_last is not null)
            {
                _viewModel.Apply(_last, _state);
            }

            UpdateTrayIcon(force: true);
            ApplyHotkeys();
            ApplyWindowTitles();
            await RefreshAsync();
        };
        var dispatcher = _window!.Dispatcher;
        Startup.OnMessage(message => dispatcher.Dispatch(() =>
        {
            if (message == InstanceMessage.Exit)
            {
                Exit();
            }
            else
            {
                ShowCard();
            }
        }));

        _shell.StartTray();
        ApplyHotkeys();
        UpdateTrayIcon(force: true);
        _timer = dispatcher.CreateTimer();
        _timer.Interval = ClosedRefresh;
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
        _ = Task.Run(_data.Housekeeping);
        _ = Task.Run(_actions.ScanAtStartup);
        _log.Info($"started on {_shell.Os}");
        if (_options.ShowCard)
        {
            // After the new window's first activation and deactivation have passed: shown at once, the card was hidden
            // again by the start's own Deactivated on Linux (a start with --show logged its place and showed nothing).
            dispatcher.DispatchDelayed(StartupShowDelay, ShowCard);
        }
    }

    /// <summary>The platform shows a new window when the app starts; the tray app keeps it hidden until asked.</summary>
    private void OnActivated()
    {
        if (!_cardVisible && !_options.IsScreenshotRun && _window is not null)
        {
            _shell.HideCard(_window);
        }
    }

    private void OnDeactivated()
    {
        if (_cardVisible && _holds == 0 && !_viewModel.Adding && !_options.IsScreenshotRun)
        {
            _log.Info("card: hidden, it lost the focus");
            HideCard();
        }
    }

    private void ToggleCard()
    {
        if (_cardVisible)
        {
            HideCard();
        }
        else if (DateTime.UtcNow - _hiddenAtUtc > ReopenGuard)
        {
            // A click on the icon first takes the focus from the card, which hides it; that click must not reopen it.
            ShowCard();
        }
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || _exiting)
        {
            return;
        }

        _refreshing = true;
        try
        {
            var detailed = _cardVisible;
            var data = _data;
            var snapshot = await Task.Run(() => data.Load(detailed));
            _last = snapshot;
            _viewModel.Apply(snapshot, _state);
            UpdateTrayIcon(force: false);
            ResizeLater();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _log.Error("refresh failed", error);
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void UpdateTrayIcon(bool force)
    {
        var format = _shell.TrayIconFormat;
        var sessions = _last?.Scan.Sessions ?? [];
        var accent = Palette.Shade(_colors.AccentBase, _theme.LightPanel ? -0.10 : 0.40);
        var state = new TrayIconState(format.Size, sessions.Count, sessions.Count(s => s.Working), _theme.LightPanel, accent, format.Template);
        if (!force && state == _iconState)
        {
            return;
        }

        _shell.UpdateTray(TrayIconRaster.Render(state), _state.Texts.Tooltip(state.Sessions, state.Working));
        _iconState = state;
    }

    private void ShowTrayMenu()
    {
        var folders = RecentFolders.Read(ClaudePaths.Default().HistoryFile, CardDataLoader.RecentFolderCount, Directory.Exists);
        _shell.ShowTrayMenu(TrayMenus.Build(_state, folders, _last?.Agents ?? [AgentKind.Claude], _actions, ShowAddAccount, ShowSettings, Exit,
            _shell.TrayMenuOpensCard ? ShowCard : null));
    }

    /// <summary>The agents to add a subscription for.</summary>
    private Task ShowAddMenuAsync() => ShowCardMenuAsync(
        TrayMenus.AddSubscription(_last?.Agents ?? AgentKinds.All, _last?.SignedIn ?? [AgentKind.Claude], () => _viewModel.StartAddCommand.Execute(null), ShowAddFolder, _actions.SignIn));

    /// <summary>"Tile settings…" in the view menu and a tile's menu: the settings on their tiles page.</summary>
    private void ShowTileSettings() => ShowSettingsPage(SettingsPageId.Tiles);

    /// <summary>The settings opened (or brought forward) on <paramref name="page"/>.</summary>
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
        if (_viewModel.SelectedTile is not { } tile)
        {
            return Task.CompletedTask;
        }

        var menu = TrayMenus.Folders(_state.Config, _viewModel.RecentFolders, _state.Texts,
            new FolderMenuActions(folder => _actions.NewAgent(tile, folder), () => _ = _actions.ChooseFolderAsync(tile), _actions.PinFolder,
                () => _ = _actions.ChoosePinnedFolderAsync())
            {
                Configurations = TileConfigMenu(tile.Id),
            });
        return ShowCardMenuAsync(menu);
    }

    /// <summary>A tile's "Configuration" entries: its own choice of its agent's configurations, saved at once.</summary>
    private IReadOnlyList<MenuEntry> TileConfigMenu(string id)
    {
        var agent = _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Row.Agent ?? AgentKind.Claude;
        return TrayMenus.TileConfig(_state.Texts, _state.Config.LaunchConfigs.For(agent), id, choice => _actions.SetSubscriptionConfig(agent, id, choice),
            () => ShowSettingsPage(SettingsPageId.Configurations));
    }

    /// <summary>
    /// One of the card's menus at the pointer, drawn by the app the same on every system (<see cref="MenuLayer"/>): in
    /// the history window for its tabs, else in the card. The chosen command runs once the menu has closed. Unlike a
    /// native menu it lives inside the card, so a click on another app hides the card with the menu.
    /// </summary>
    /// <param name="owner">The window the menu belongs to (the history window for its tabs); null = the card.</param>
    private async Task ShowCardMenuAsync(IReadOnlyList<MenuEntry> menu, Window? owner = null)
    {
        var host = owner is not null && ReferenceEquals(owner, _historyWindow) ? (IMenuHost?)_historyPage : _page;
        if (host is not null && await host.Menus.ShowAsync(menu) is { } chosen)
        {
            chosen.Run();
        }
    }

    private void ShowAddAccount()
    {
        ShowCard();
        _viewModel.StartAddCommand.Execute(null);
    }

    private void ApplyTheme() => ApplyColors(_shell.ReadTheme());

    /// <summary>A language change renames the open windows (their titles are set when they open).</summary>
    private void ApplyWindowTitles()
    {
        var texts = _state.Texts;
        _window?.Title = texts.AppTitle;
        PanelTitleBars.Rename(_settingsWindow, texts.Settings);
        PanelTitleBars.Rename(_historyWindow, texts.SearchSessions);
    }

    private void ApplyColors(ThemeInfo theme)
    {
        _theme = theme;
        _colors = Palette.For(theme.LightApps, theme.Transparency, theme.Accent);
        if (Application.Current is { } app)
        {
            ThemeResources.Apply(app.Resources, _colors);
            app.UserAppTheme = theme.LightApps ? AppTheme.Light : AppTheme.Dark;
        }

        if (_window is not null)
        {
            _shell.StyleCard(_window, _colors);
        }

        if (_historyWindow is not null)
        {
            _shell.StylePanelWindow(_historyWindow, _colors);
        }

        if (_settingsWindow is not null)
        {
            _shell.StylePanelWindow(_settingsWindow, _colors);
        }

        PanelTitleBars.Recolor(_historyWindow, _colors);
        PanelTitleBars.Recolor(_settingsWindow, _colors);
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
