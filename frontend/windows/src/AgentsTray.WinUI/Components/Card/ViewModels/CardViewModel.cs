using System.Globalization;
using System.Windows.Input;
using AgentsTray.Protocol;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Sessions;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Platform;
using AgentsTray.WinUI.Components.Card.Helpers;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Machines.Helpers;
using AgentsTray.WinUI.Components.History.ViewModels;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels;
using AgentsTray.WinUI.Design;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Card.ViewModels;

/// <summary>
///     The card's content: a tile per subscription and agent login (limit rings around the agent's mark,
///     the selected tile's details below; "New agent" and the arrow's folder menu start the selected tile's
///     agent), active and recent sessions, and
///     panels in place of the whole card (add subscription; the session search and the settings where
///     they do not open in windows of their own).
/// </summary>
public sealed partial class CardViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>The subscription tiles: Claude's, then Codex's and Antigravity's.</summary>
    public IReadOnlyList<AccountItem> Accounts
    {
        get => _accounts;
        private set => SetList(ref _accounts, value);
    }

    /// <summary>The tiles or icons in the rows they are drawn in (<see cref="TileLayout" />); empty in the list mode.</summary>
    public IReadOnlyList<TileRowItem> TileRows
    {
        get => _tileRows;
        private set => SetList(ref _tileRows, value);
    }

    /// <summary>The list mode's lines: the subscriptions the search keeps.</summary>
    public IReadOnlyList<AccountItem> ListTiles
    {
        get => _listTiles;
        private set => SetList(ref _listTiles, value);
    }

    /// <summary>One row of tiles, two rows of icons, or the list (more than sixteen subscriptions, or chosen).</summary>
    public TileMode TileMode
    {
        get => _tileMode;
        private set
        {
            if (Set(ref _tileMode, value))
            {
                Raise(nameof(ShowTileRows));
                Raise(nameof(ShowTileList));
                Raise(nameof(ViewIcon));
            }
        }
    }

    public bool ShowTileRows => TileMode != TileMode.List;

    public bool ShowTileList => TileMode == TileMode.List;

    /// <summary>How many subscriptions' tiles are hidden (config <c>tiles</c>): the view menu offers to show them.</summary>
    public int HiddenTileCount
    {
        get => _hiddenTileCount;
        private set
        {
            if (Set(ref _hiddenTileCount, value)) Raise(nameof(AllTilesHidden));
        }
    }

    /// <summary>The tiles' pages (more than four tiles): a dot each under them; empty with one page.</summary>
    public IReadOnlyList<PageDot> PageDots
    {
        get => _pageDots;
        private set
        {
            if (SetList(ref _pageDots, value))
            {
                Raise(nameof(ShowPager));
                Raise(nameof(CanGoToPreviousPage));
                Raise(nameof(CanGoToNextPage));
            }
        }
    }

    public bool ShowPager => PageDots.Count > 1;

    public bool CanGoToPreviousPage => _tilePage > 0;

    public bool CanGoToNextPage => _tilePage < PageDots.Count - 1;

    /// <summary>The arrows beside the dots.</summary>
    public ICommand PreviousPageCommand { get; }

    public ICommand NextPageCommand { get; }

    /// <summary>Every tile is hidden: the tile area says how to bring them back.</summary>
    public bool AllTilesHidden => HiddenTileCount > 0 && Accounts.Count == 0;

    /// <summary>The list's search box: the lines keep the subscriptions whose name, agent or plan hold every word.</summary>
    public string TileQuery
    {
        get => _tileQuery;
        set
        {
            if (Set(ref _tileQuery, value ?? "")) ListTiles = FilterTiles(Accounts);
        }
    }

    public IReadOnlyList<SessionItem> Sessions
    {
        get => _sessions;
        private set
        {
            if (SetList(ref _sessions, value)) Raise(nameof(HasNoSessions));
        }
    }

    public IReadOnlyList<RecentItem> Recent
    {
        get => _recent;
        private set
        {
            if (SetList(ref _recent, value)) Raise(nameof(HasRecent));
        }
    }

    /// <summary>"New agent" button tooltip: what the selected tile starts ("Claude · Work", "Codex") and the folder.</summary>
    public string NewAgentTip
    {
        get => _newAgentTip;
        private set
        {
            if (Set(ref _newAgentTip, value)) Raise(nameof(NewAgentButtonTip));
        }
    }

    /// <summary>Recent folders of every agent, newest first (the arrow's "new agent in…" menu).</summary>
    public IReadOnlyList<string> RecentFolders { get; private set; } = [];

    /// <summary>The launch methods found: each tile shows its own one's icon (set by the shell; the next Apply shows it).</summary>
    public LaunchAppsSnapshot? LaunchApps { get; set; }

    /// <summary>The selected tile: "New agent" and the arrow's folders start its agent.</summary>
    public AccountRow? SelectedTile => Accounts.FirstOrDefault(item => item.IsSelected)?.Row;

    public bool HasNoSessions => Sessions.Count == 0;

    public bool HasRecent => Recent.Count > 0;

    public string SessionCount
    {
        get => _sessionCount;
        private set => Set(ref _sessionCount, value);
    }

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>Where "New agent" starts (pinned, last or home): the launch line under the title strip.</summary>
    public string DefaultFolder
    {
        get => _defaultFolder;
        private set => Set(ref _defaultFolder, value);
    }

    /// <summary>The default folder is pinned: the launch line shows a pin before it.</summary>
    public bool FolderPinned
    {
        get => _folderPinned;
        private set => Set(ref _folderPinned, value);
    }

    /// <summary>What "New agent" starts: the selected tile's "Claude · Work", "Codex"; empty without a tile.</summary>
    public string LaunchName
    {
        get => _launchName;
        private set
        {
            if (Set(ref _launchName, value)) Raise(nameof(HasLaunchName));
        }
    }

    public bool HasLaunchName => LaunchName.Length > 0;

    /// <summary>The title strip's "2 working · 1 idle".</summary>
    public string SessionSummary
    {
        get => _sessionSummary;
        private set => Set(ref _sessionSummary, value);
    }

    public bool SearchInCard { get; }

    /// <summary>Which way the card opens from the tray icon, set before every show (IPlatformShell.CardDirectionFor).</summary>
    public CardDirection Direction
    {
        get => _direction;
        set
        {
            if (Set(ref _direction, value))
            {
                Raise(nameof(OpensDownward));
                Raise(nameof(TitleStripAtBottom));
            }
        }
    }

    /// <summary>The card hangs from a tray at the top: its sections in reverse order, the gear first and the launch line last.</summary>
    public bool OpensDownward => Direction == CardDirection.Downward;

    /// <summary>The card's top is the window caption, which takes no clicks (IPlatformShell.CaptionFixedOnTop: Windows).</summary>
    public bool CaptionFixedOnTop { get; init; }

    /// <summary>
    ///     A card that opens downward is mirrored whole, its title strip at the bottom, except where the top is the window
    ///     caption: there the strip stays on top, or the gear would sit in the caption.
    /// </summary>
    public bool TitleStripAtBottom => OpensDownward && !CaptionFixedOnTop;

    public bool SettingsInCard { get; }

    /// <summary>
    ///     The session search is open: in its own window, or in place of the card's content (<see cref="SearchInCard" />
    ///     ).
    /// </summary>
    public bool Searching
    {
        get => _searching;
        private set
        {
            if (Set(ref _searching, value))
            {
                Raise(nameof(ShowMain));
                Raise(nameof(ShowSearchPanel));
                SearchingChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public bool ShowSearchPanel => Searching && SearchInCard;

    public SessionSearchViewModel Search { get; }

    /// <summary>The settings are open: in their own window, or in place of the card's content (<see cref="SettingsInCard" />).</summary>
    public bool SettingsOpen
    {
        get => _settingsOpen;
        private set
        {
            if (Set(ref _settingsOpen, value))
            {
                Raise(nameof(ShowMain));
                Raise(nameof(ShowSettingsPanel));
                SettingsOpenChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public bool ShowSettingsPanel => SettingsOpen && SettingsInCard;

    public SettingsViewModel Settings { get; }

    /// <summary>The add-subscription panel replaces the card's content while it is open.</summary>
    public bool Adding
    {
        get => _adding;
        private set
        {
            if (Set(ref _adding, value))
            {
                Raise(nameof(ShowMain));
                AddingChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public bool ShowMain => !Adding && !ShowSearchPanel && !ShowSettingsPanel;

    public string AccountName
    {
        get => _accountName;
        set => Set(ref _accountName, value);
    }

    /// <summary>The token being typed; cleared whenever the panel closes or the subscription was added.</summary>
    public string AccountToken
    {
        get => _accountToken;
        set => Set(ref _accountToken, value);
    }

    public string? AddError
    {
        get => _addError;
        private set
        {
            if (Set(ref _addError, value)) Raise(nameof(HasAddError));
        }
    }

    public bool HasAddError => AddError is not null;

    public bool Busy
    {
        get => _busy;
        private set
        {
            if (Set(ref _busy, value)) ((RelayCommand)ConfirmAddCommand).RaiseCanExecuteChanged();
        }
    }

    public ICommand NewAgentCommand { get; }

    public ICommand FoldersMenuCommand { get; }

    public ICommand StartAddCommand { get; }

    /// <summary>"+" next to the tiles: a menu of agents first (<see cref="AddMenuRequested" />).</summary>
    public ICommand AddMenuCommand { get; }

    /// <summary>The view button under "+" (<see cref="ViewMenuRequested" />), showing the current view's icon.</summary>
    public ICommand ViewMenuCommand { get; }

    public string ViewIcon => Icons.ForView(TileMode);

    public ICommand CancelAddCommand { get; }

    public ICommand ConfirmAddCommand { get; }

    public ICommand GetTokenCommand { get; }

    public ICommand OpenSearchCommand { get; }

    /// <summary>The gear at the bottom of the card (<see cref="SettingsRequested" />).</summary>
    public ICommand OpenSettingsCommand { get; }

    /// <summary>The button of a card without agents (<see cref="InstallationsRequested" />).</summary>
    public ICommand OpenInstallationsCommand { get; }

    /// <summary>
    ///     Some agent's executable is found. Without one the card shows neither the launch line nor the tiles, only the way to
    ///     Installations, where agents can be installed.
    /// </summary>
    public bool HasAgents
    {
        get => _hasAgents;
        private set
        {
            if (Set(ref _hasAgents, value)) Raise(nameof(NoAgents));
        }
    }

    public bool NoAgents => !HasAgents;

    public event EventHandler? AddingChanged;

    /// <summary>The search opened (the shell reads the sessions for it) or closed.</summary>
    public event EventHandler? SearchingChanged;

    /// <summary>"History" while the search is already open: bring its window forward.</summary>
    public event EventHandler? SearchShownAgain;

    /// <summary>The settings opened or closed.</summary>
    public event EventHandler? SettingsOpenChanged;

    /// <summary>The gear: the shell opens the settings, or brings their window forward.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>"Open Installations" of a card without agents: the shell opens the settings on that page.</summary>
    public event EventHandler? InstallationsRequested;

    /// <summary>"+" next to the tiles: the shell asks which agent the subscription is for.</summary>
    public event EventHandler? AddMenuRequested;

    /// <summary>The arrow next to "New agent": the shell shows the folders as a menu (the card keeps its size).</summary>
    public event EventHandler? FoldersMenuRequested;

    /// <summary>The view button under "+": the menu of views (tiles, icons, list) with the current one checked.</summary>
    public event EventHandler? ViewMenuRequested;

    /// <summary>A right click on a tile (its id): the tile's menu.</summary>
    public event EventHandler<string>? TileMenuRequested;

    /// <summary>The configuration in a tile's details was clicked: its configuration menu (the tile's id).</summary>
    public event EventHandler<string>? ConfigMenuRequested;

    /// <summary>The tiles turned to another page: +1 forward, -1 back (the view slides the new page in from that side).</summary>
    public event EventHandler<int>? PageTurned;

    /// <summary>The recent finished sessions the card lists (pins included).</summary>
    public const int RecentSessionCount = 5;

    /// <summary>The recent folders the card's folder menus offer.</summary>
    public const int RecentFolderCount = 8;

    private readonly ICardActions? _actions;
    private readonly ICommand _goToPage;
    private readonly RowCommands _rows;
    private string _accountName = "";
    private string _accountToken = "";
    private IReadOnlyList<AccountItem> _accounts = [];
    private string? _addError;
    private bool _adding;
    private bool _busy;
    private string _defaultFolder = "";
    private CardDirection _direction;
    private string? _error;
    private bool _folderPinned;
    private bool _hasAgents = true;
    private int _hiddenTileCount;
    private int? _lastCount;
    private string _launchName = "";
    private IReadOnlyList<AccountItem> _listTiles = [];
    private TileLooks _looks = TileLooks.None;
    private string _newAgentTip = "";
    private IReadOnlyList<PageDot> _pageDots = [];
    private IReadOnlyList<RecentItem> _recent = [];
    private IReadOnlyList<RecentSession> _recentSessions = [];
    private bool _searching;
    private string? _selectedKey;
    private string _sessionCount = "";
    private string _sessionSummary = "";
    private IReadOnlyList<SessionItem> _sessions = [];
    private bool _settingsOpen;
    private Texts _texts;
    private TileMode _tileMode = TileMode.Row;
    private int _tilePage;
    private string _tileQuery = "";
    private IReadOnlyList<TileRowItem> _tileRows = [];
    private TileMode? _view;

    /// <param name="searchInCard">The session search opens inside the card (where the platform has no history window).</param>
    /// <param name="settingsInCard">The settings open inside the card (where the platform has no settings window).</param>
    /// <param name="terminal">The terminal setting the platform has: Windows Terminal, a Linux emulator, or none.</param>
    /// <param name="showHotkeys">The settings offer global shortcuts (where the platform has them).</param>
    public CardViewModel(ICardActions actions, Texts texts, bool searchInCard, bool settingsInCard,
        TerminalSetting terminal, bool showHotkeys)
    {
        _texts = texts;
        SearchInCard = searchInCard;
        SettingsInCard = settingsInCard;
        _rows = new RowCommands(
            new RelayCommand<AccountRow>(row => _ = actions.RemoveAccountAsync(row)),
            new RelayCommand<SessionRow>(row => _ = FocusAsync(actions, row)),
            new RelayCommand<string>(actions.OpenFolder),
            new RelayCommand<SessionRow>(row => _ = actions.StopAsync(row)),
            new RelayCommand<RecentRow>(row =>
            {
                CloseSearch();
                actions.Resume(row);
            }),
            new RelayCommand<string>(SelectAccount),
            new RelayCommand<string>(id => TileMenuRequested?.Invoke(this, id)),
            new RelayCommand<string>(id => ConfigMenuRequested?.Invoke(this, id)),
            new RelayCommand<RecentRow>(actions.TogglePinnedSession),
            new RelayCommand<SessionRow>(RequestFolder));
        Search = new SessionSearchViewModel(_rows, texts, CloseSearch);
        Settings = new SettingsViewModel(actions, texts, terminal, showHotkeys, CloseSettings);
        Search.FoldersRead += (_, _) => Settings.SetKnownFolders(KnownFolders());
        NewAgentCommand = new RelayCommand(() =>
        {
            if (SelectedTile is { IsAvailable: true } tile) actions.NewAgent(tile, null);
        });
        FoldersMenuCommand = new RelayCommand(() => FoldersMenuRequested?.Invoke(this, EventArgs.Empty));
        OpenSearchCommand = new RelayCommand(OpenSearch);
        OpenSettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        OpenInstallationsCommand = new RelayCommand(() => InstallationsRequested?.Invoke(this, EventArgs.Empty));
        StartAddCommand = new RelayCommand(() => Adding = true);
        AddMenuCommand = new RelayCommand(() => AddMenuRequested?.Invoke(this, EventArgs.Empty));
        ViewMenuCommand = new RelayCommand(() => ViewMenuRequested?.Invoke(this, EventArgs.Empty));
        _goToPage = new RelayCommand<int>(GoToPage);
        PreviousPageCommand = new RelayCommand(() => GoToPage(_tilePage - 1));
        NextPageCommand = new RelayCommand(() => GoToPage(_tilePage + 1));
        _actions = actions;
        CancelAddCommand = new RelayCommand(CloseAdd);
        GetTokenCommand = new RelayCommand(() => actions.OpenSetupToken(null));
        ConfirmAddCommand = new RelayCommand(async () => await ConfirmAddAsync(actions), () => !Busy);
    }

    /// <summary>A tile's look as saved, for its menu; <paramref name="key" /> is the tile's subscription key.</summary>
    public TileLook LookOf(string key)
    {
        return _looks.For(key);
    }

    /// <summary>The view menu: shows the subscriptions as <paramref name="view" /> and saves the choice.</summary>
    public void ChooseView(TileMode view)
    {
        _view = view;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
        _actions?.SetSubscriptionView(view);
    }

    public void Apply(SessionsSnapshot snapshot, IBackendState state)
    {
        var texts = state.Texts;
        var accounts = state.Accounts;
        HasAgents = snapshot.AnyAgent;
        var showAgent = snapshot.Installed.Count > 1;
        T = texts;
        DefaultFolder = state.Config.DefaultFolder;
        FolderPinned = state.Config.PinnedFolder is not null;
        _view = state.Config.SubscriptionView;
        _looks = state.Config.Tiles;
        var rows = AccountRows(snapshot, state, showAgent, LaunchApps, Machines);
        var shown = rows.Where(row => !_looks.IsHidden(row.Key)).ToList();
        ShowAccounts(shown);
        HiddenTileCount = rows.Count - shown.Count;
        Raise(nameof(AllTilesHidden));
        _attaching = FreshAttaches(snapshot);
        Sessions = snapshot.Sessions.Select(s =>
            new SessionItem(CardRows.Session(s, texts, accounts, showAgent, snapshot.Now,
                FolderMarks.MappingOf(Folders, s), MachineNameOf(s.MachineId)) with
            {
                Attaching = s.IsDetached && _attaching.ContainsKey(AttachKey(s.MachineId, s.Pid))
            }, _rows, texts)).ToList();
        SessionCount = Sessions.Count > 0 ? Sessions.Count.ToString(CultureInfo.InvariantCulture) : "";
        var working = snapshot.Sessions.Count(s => s.Working);
        SessionSummary = texts.SessionSummary(working, snapshot.Sessions.Count - working);
        Error = snapshot.Error is null ? null : texts.ReadError;
        if (snapshot.Detailed)
        {
            _recentSessions = snapshot.Recent;
            RecentFolders = snapshot.RecentFolders;
        }

        // Pinned sessions first, in the places of the newest others (a running one shows under Active sessions instead).
        var running = snapshot.Sessions.Select(session => session.SessionId).ToHashSet();
        Recent = RecentList.Compose(_recentSessions, state.Config.PinnedSessions, running,
                RecentSessionCount)
            .Select(entry =>
                new RecentItem(CardRows.Recent(entry.Session, texts, snapshot.Now, showAgent, entry.IsPinned, accounts,
                        new RecentPlaces(Folders, Machines)),
                    _rows, texts))
            .ToList();
        Search.ApplyConfig(state.Config.History, state.Config.PinnedSessions, accounts);
        Settings.SetKnownFolders(KnownFolders());

        // The settings list every subscription, hidden tiles too (that is where they come back); each page takes the
        // machines it shows.
        Settings.Apply(state, rows, snapshot);
    }

    public void CloseSearch()
    {
        Searching = false;
    }

    /// <summary>Opens the settings (the tray menu's "Settings…", the gear).</summary>
    public void OpenSettings()
    {
        SettingsOpen = true;
    }

    /// <summary>A tile's menu: hides the tile at once (the next refresh drops it from the card).</summary>
    public void HideTile(string key)
    {
        if (TileOf(key) is { } tile) _actions?.SetTileLook(tile.MachineId, tile.Id, LookOf(key) with { Hidden = true });
    }

    /// <summary>A tile's menu: its background.</summary>
    public void SetTileColor(string key, TileColor color)
    {
        if (TileOf(key) is { } tile) _actions?.SetTileLook(tile.MachineId, tile.Id, LookOf(key) with { Color = color });
    }

    /// <summary>The tile of a subscription key (<see cref="AccountRow.Key" />); null when it is not on the card.</summary>
    public AccountRow? TileOf(string key)
    {
        return Accounts.FirstOrDefault(item => item.Row.Key == key)?.Row;
    }

    /// <summary>The view menu: every hidden tile back.</summary>
    public void ShowAllTiles()
    {
        _actions?.ShowAllTiles();
    }

    public void CloseSettings()
    {
        if (SettingsOpen)
        {
            SettingsOpen = false;
            Settings.Closed();
        }
    }

    public void CloseAdd()
    {
        AccountToken = "";
        AccountName = "";
        AddError = null;
        Adding = false;
    }

    /// <summary>
    ///     Every subscription of every agent installed on its machine (its executable found there), Claude's first, this
    ///     computer's before a server's; an agent that is not installed shows none, whatever subscriptions it has. A main
    ///     subscription that is not signed in yet shows too: "New agent" on it starts the agent, which asks for the sign-in.
    ///     A subscription is the default when its agent is the default agent and it is that agent's default subscription.
    ///     What a tile shows of a server's subscription comes from that server (its usage, plan and configurations).
    /// </summary>
    /// <param name="apps">The launch methods found (each tile's icon); null while they are not known.</param>
    private static List<AccountRow> AccountRows(SessionsSnapshot snapshot, IBackendState state, bool showAgent,
        LaunchAppsSnapshot? apps, IReadOnlyList<Domain.Config.Machines.Machine> machines)
    {
        var texts = state.Texts;
        var accounts = state.Accounts;
        var defaultAgent = AgentKinds.LaunchDefault(state.Config.DefaultAgent, snapshot.Installed);
        return AgentKinds.All
            .SelectMany(accounts.Of)
            .Where(account => snapshot.InstalledOn(account.MachineId).Contains(account.Agent))
            .Select(account =>
            {
                var usage = snapshot.UsageOf(account);
                var plan = account.Agent == AgentKind.Claude
                    ? account.IsMain ? snapshot.MainPlanOf(account.MachineId) : null
                    : usage?.Plan;
                var isDefault = defaultAgent == account.Agent && account.Key == accounts.DefaultFor(account.Agent).Key;
                var config = state.LaunchConfigsOf(account.MachineId, account.Agent).ForSubscription(account.Id)?.Name ??
                             "";
                var app = apps?.Find(apps.Resolve(
                    state.Config.LaunchMethods.ForSubscription(account.Agent, account.Key)));
                var machine = machines.FirstOrDefault(item => item.Id == account.MachineId);
                return CardRows.Account(account, plan, usage, isDefault, texts, snapshot.Now, showAgent,
                    machine?.Name ?? "") with
                {
                    SignInFirst = CardRows.SignsInFirst(account, snapshot),
                    IsAvailable = account.IsLocal || MachineStates.IsAvailable(machine),
                    UnavailableText = account.IsLocal || MachineStates.IsAvailable(machine) || machine is null
                        ? ""
                        : MachineStates.UnavailableText(machine, texts),
                    ConfigName = config,
                    ConfigTip = config.Length > 0
                        ? string.Format(CultureInfo.InvariantCulture, texts.ConfigurationTip, config)
                        : "",
                    LaunchApp = app,
                    LaunchTip = app is null ? "" : Texts.Fill(texts.LaunchMethodTip, texts.AppName(app))
                };
            })
            .ToList();
    }

    /// <summary>
    ///     Keeps the selected tile across refreshes; without one (or when it is gone) the default tile, else the first. The
    ///     tiles' page stays where it was turned to; it moves to the selected tile's page only when the selection or the
    ///     view changes (a refresh never turns it back).
    /// </summary>
    private void ShowAccounts(IReadOnlyList<AccountRow> rows)
    {
        var selected = rows.FirstOrDefault(row => row.Key == _selectedKey) ??
                       rows.FirstOrDefault(row => row.IsDefault) ?? rows.FirstOrDefault();
        var selectionMoved = selected?.Key != _selectedKey;
        _selectedKey = selected?.Key;

        var layout = TileLayout.For(rows.Count, ViewFor(rows.Count));
        var icons = layout.Mode == TileMode.TwoRows;
        Accounts = rows.Select(row => new AccountItem(row, row.Key == _selectedKey, _rows, T)
        {
            Icon = icons, Tint = _looks.For(row.Key).Color, Progress = LaunchProgressOf(row)
        }).ToList();
        if (selectionMoved || layout.Mode != TileMode)
            _tilePage = selected is null ? 0 : layout.PageOf(rows.ToList().IndexOf(selected));

        _tilePage = layout.ClampPage(_tilePage);
        TileRows = layout.PageRows(Accounts, _tilePage)
            .Select(tiles => new TileRowItem(new ValueList<AccountItem>(tiles))).ToList();
        PageDots = layout.PageCount > 1
            ? Enumerable.Range(0, layout.PageCount).Select(page => new PageDot(page, page == _tilePage, _goToPage))
                .ToList()
            : [];
        ListTiles = layout.Mode == TileMode.List ? FilterTiles(Accounts) : [];
        TileMode = layout.Mode;
        // The tile's launch configuration shows after the subscription (none: nothing); a server's that cannot be
        // reached says why instead.
        NewAgentTip = selected is null ? DefaultFolder
            : selected.IsAvailable ? $"{selected.LaunchName} · {DefaultFolder}"
            : selected.UnavailableText;
        LaunchName = selected?.LaunchName ?? "";
        CanStartAgent = selected is { IsAvailable: true };
        ShowLaunchNote(selected);
    }

    /// <summary>
    ///     The chosen view, else the one the number fits; when the number has just grown past a limit of that view, the next
    ///     view once, saved as the choice (<see cref="TileLayout.AutoSwitch" />).
    /// </summary>
    private TileMode ViewFor(int count)
    {
        var view = _view ?? TileLayout.DefaultView(count);
        if (_lastCount is { } previous && TileLayout.AutoSwitch(previous, count, view) is { } next)
        {
            view = next;
            _view = next;
            _actions?.SetSubscriptionView(next);
        }

        _lastCount = count;
        return view;
    }

    private IReadOnlyList<AccountItem> FilterTiles(IReadOnlyList<AccountItem> tiles)
    {
        return tiles.Where(tile => TileLayout.Matches(tile.Row, TileQuery)).ToList();
    }

    /// <summary>The project folders the settings' history page offers: the recent ones and every folder the history read.</summary>
    private IReadOnlyList<string> KnownFolders()
    {
        return RecentFolders.Concat(Search.Folders).Select(HistoryFolders.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private void SelectAccount(string key)
    {
        _selectedKey = key;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
    }

    /// <summary>A dot or an arrow under the tiles: that page (the selection stays).</summary>
    private void GoToPage(int page)
    {
        if (page < 0 || page >= PageDots.Count || page == _tilePage) return;

        var direction = page > _tilePage ? 1 : -1;
        _tilePage = page;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
        Raise(nameof(CanGoToPreviousPage));
        Raise(nameof(CanGoToNextPage));
        PageTurned?.Invoke(this, direction);
    }

    /// <summary>
    ///     "History": opens the search afresh, or, while it is already open (in its window, with the card opened again), only
    ///     brings it forward with the query and the tab kept (<see cref="SearchShownAgain" />): starting it over left it
    ///     saying
    ///     "Reading sessions…" behind other windows, since nothing read them again.
    /// </summary>
    private void OpenSearch()
    {
        if (Searching)
        {
            SearchShownAgain?.Invoke(this, EventArgs.Empty);
            return;
        }

        Search.Begin(T);
        Searching = true;
    }

    private async Task ConfirmAddAsync(ICardActions actions)
    {
        Busy = true;
        try
        {
            AddError = await actions.AddAccountAsync(null, AccountName, AccountToken);
            if (AddError is null) CloseAdd();
        }
        finally
        {
            AccountToken = AddError is null ? "" : AccountToken;
            Busy = false;
        }
    }
}