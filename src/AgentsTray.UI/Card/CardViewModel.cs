using System.Globalization;
using System.Windows.Input;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;
using AgentsTray.UI.Design;

namespace AgentsTray.UI.Card;

/// <summary>What the card (and its settings) does when its buttons are used; implemented by the shell's AgentActions.</summary>
public interface ICardActions : ISettingsActions
{
    /// <summary>Starts the tile's agent (Claude on that subscription) in the folder (the default folder when null).</summary>
    void NewAgent(AccountRow tile, string? folder);

    void Resume(RecentRow row);
    Task FocusAsync(SessionRow row);
    void OpenFolder(string? folder);
    Task StopAsync(SessionRow row);

    /// <summary>The view menu under "+", or a limit reached: the subscriptions as tiles, icons or a list (saved in config.json).</summary>
    void SetSubscriptionView(TileMode view);
}

/// <summary>
/// The card's content: a tile per subscription and agent login (limit rings around the agent's mark,
/// the selected tile's details below; "New agent" and the arrow's folder menu start the selected tile's
/// agent), active and recent sessions, and
/// panels in place of the whole card (add subscription; the session search and the settings where
/// they do not open in windows of their own).
/// </summary>
public sealed class CardViewModel : ObservableObject
{
    private readonly RowCommands _rows;
    private Texts _texts;
    private IReadOnlyList<AccountItem> _accounts = [];
    private IReadOnlyList<TileRowItem> _tileRows = [];
    private IReadOnlyList<AccountItem> _listTiles = [];
    private TileMode _tileMode = TileMode.Row;
    private string _tileQuery = "";
    private TileMode? _view;
    private int? _lastCount;
    private ICardActions? _actions;
    private string? _selectedAccountId;
    private IReadOnlyList<SessionItem> _sessions = [];
    private IReadOnlyList<RecentItem> _recent = [];
    private string _newAgentTip = "";
    private IReadOnlyList<string> _recentFolders = [];
    private string _sessionCount = "";
    private string? _error;
    private string _defaultFolder = "";
    private bool _folderPinned;
    private string _launchName = "";
    private string _sessionSummary = "";
    private bool _searching;
    private bool _settingsOpen;
    private bool _adding;
    private string _accountName = "";
    private string _accountToken = "";
    private string? _addError;
    private bool _busy;

    /// <param name="panelsInCard">The session search and the settings open inside the card (where the platform has no second window).</param>
    /// <param name="windowsTerminal">The settings offer the Windows Terminal choice (new window or tab).</param>
    /// <param name="showHotkeys">The settings offer global shortcuts (where the platform has them).</param>
    public CardViewModel(ICardActions actions, Texts texts, bool panelsInCard, bool windowsTerminal, bool showHotkeys)
    {
        _texts = texts;
        SearchInCard = panelsInCard;
        _rows = new RowCommands(
            removeAccount: new Command<AccountRow>(row => _ = actions.RemoveAccountAsync(row)),
            focus: new Command<SessionRow>(row => _ = actions.FocusAsync(row)),
            openFolder: new Command<string>(actions.OpenFolder),
            stop: new Command<SessionRow>(row => _ = actions.StopAsync(row)),
            resume: new Command<RecentRow>(row =>
            {
                CloseSearch();
                actions.Resume(row);
            }),
            selectAccount: new Command<string>(SelectAccount));
        Search = new SessionSearchViewModel(_rows, texts, CloseSearch);
        Settings = new SettingsViewModel(actions, texts, windowsTerminal, showHotkeys, CloseSettings);
        NewAgentCommand = new Command(() =>
        {
            if (SelectedTile is { } tile)
            {
                actions.NewAgent(tile, null);
            }
        });
        FoldersMenuCommand = new Command(() => FoldersMenuRequested?.Invoke(this, EventArgs.Empty));
        OpenSearchCommand = new Command(OpenSearch);
        OpenSettingsCommand = new Command(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        StartAddCommand = new Command(() => Adding = true);
        AddMenuCommand = new Command(() => AddMenuRequested?.Invoke(this, EventArgs.Empty));
        ViewMenuCommand = new Command(() => ViewMenuRequested?.Invoke(this, EventArgs.Empty));
        _actions = actions;
        CancelAddCommand = new Command(CloseAdd);
        GetTokenCommand = new Command(actions.OpenSetupToken);
        ConfirmAddCommand = new Command(async () => await ConfirmAddAsync(actions), () => !Busy);
    }

    public Texts T { get => _texts; private set => Set(ref _texts, value); }

    /// <summary>The subscription tiles: Claude's, then Codex's and Antigravity's.</summary>
    public IReadOnlyList<AccountItem> Accounts { get => _accounts; private set => SetList(ref _accounts, value); }

    /// <summary>The tiles or icons in the rows they are drawn in (<see cref="TileLayout"/>); empty in the list mode.</summary>
    public IReadOnlyList<TileRowItem> TileRows { get => _tileRows; private set => SetList(ref _tileRows, value); }

    /// <summary>The list mode's lines: the subscriptions the search keeps.</summary>
    public IReadOnlyList<AccountItem> ListTiles { get => _listTiles; private set => SetList(ref _listTiles, value); }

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

    /// <summary>The list's search box: the lines keep the subscriptions whose name, agent or plan hold every word.</summary>
    public string TileQuery
    {
        get => _tileQuery;
        set
        {
            if (Set(ref _tileQuery, value ?? ""))
            {
                ListTiles = FilterTiles(Accounts);
            }
        }
    }

    public IReadOnlyList<SessionItem> Sessions
    {
        get => _sessions;
        private set
        {
            if (SetList(ref _sessions, value))
            {
                Raise(nameof(HasNoSessions));
            }
        }
    }

    public IReadOnlyList<RecentItem> Recent
    {
        get => _recent;
        private set
        {
            if (SetList(ref _recent, value))
            {
                Raise(nameof(HasRecent));
            }
        }
    }

    /// <summary>"New agent" button tooltip: what the selected tile starts ("Claude · Work", "Codex") and the folder.</summary>
    public string NewAgentTip { get => _newAgentTip; private set => Set(ref _newAgentTip, value); }

    /// <summary>Recent folders of every agent, newest first (the arrow's "new agent in…" menu).</summary>
    public IReadOnlyList<string> RecentFolders => _recentFolders;

    /// <summary>The selected tile: "New agent" and the arrow's folders start its agent.</summary>
    public AccountRow? SelectedTile => Accounts.FirstOrDefault(item => item.IsSelected)?.Row;

    public bool HasNoSessions => Sessions.Count == 0;

    public bool HasRecent => Recent.Count > 0;

    public string SessionCount { get => _sessionCount; private set => Set(ref _sessionCount, value); }

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value))
            {
                Raise(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    /// <summary>Where "New agent" starts (pinned, last or home): the launch line under the title strip.</summary>
    public string DefaultFolder { get => _defaultFolder; private set => Set(ref _defaultFolder, value); }

    /// <summary>The default folder is pinned: the launch line shows a pin before it.</summary>
    public bool FolderPinned { get => _folderPinned; private set => Set(ref _folderPinned, value); }

    /// <summary>What "New agent" starts: the selected tile's "Claude · Work", "Codex"; empty without a tile.</summary>
    public string LaunchName
    {
        get => _launchName;
        private set
        {
            if (Set(ref _launchName, value))
            {
                Raise(nameof(HasLaunchName));
            }
        }
    }

    public bool HasLaunchName => LaunchName.Length > 0;

    /// <summary>The title strip's "2 working · 1 idle".</summary>
    public string SessionSummary { get => _sessionSummary; private set => Set(ref _sessionSummary, value); }

    public bool SearchInCard { get; }

    /// <summary>The session search is open: in its own window, or in place of the card's content (<see cref="SearchInCard"/>).</summary>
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

    /// <summary>The settings are open: in their own window, or in place of the card's content (<see cref="SearchInCard"/>).</summary>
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

    public bool ShowSettingsPanel => SettingsOpen && SearchInCard;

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

    public string AccountName { get => _accountName; set => Set(ref _accountName, value); }

    /// <summary>The token being typed; cleared whenever the panel closes or the subscription was added.</summary>
    public string AccountToken { get => _accountToken; set => Set(ref _accountToken, value); }

    public string? AddError
    {
        get => _addError;
        private set
        {
            if (Set(ref _addError, value))
            {
                Raise(nameof(HasAddError));
            }
        }
    }

    public bool HasAddError => AddError is not null;

    public bool Busy
    {
        get => _busy;
        private set
        {
            if (Set(ref _busy, value))
            {
                ((Command)ConfirmAddCommand).ChangeCanExecute();
            }
        }
    }

    public event EventHandler? AddingChanged;

    /// <summary>The search opened (the shell reads the sessions for it) or closed.</summary>
    public event EventHandler? SearchingChanged;

    /// <summary>The settings opened or closed.</summary>
    public event EventHandler? SettingsOpenChanged;

    /// <summary>The gear: the shell opens the settings, or brings their window forward.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>"+" next to the tiles: the shell asks which agent the subscription is for.</summary>
    public event EventHandler? AddMenuRequested;

    /// <summary>The arrow next to "New agent": the shell shows the folders as a menu (the card keeps its size).</summary>
    public event EventHandler? FoldersMenuRequested;

    /// <summary>The view button under "+": the menu of views (tiles, icons, list) with the current one checked.</summary>
    public event EventHandler? ViewMenuRequested;

    public ICommand NewAgentCommand { get; }
    public ICommand FoldersMenuCommand { get; }
    public ICommand StartAddCommand { get; }

    /// <summary>"+" next to the tiles: a menu of agents first (<see cref="AddMenuRequested"/>).</summary>
    public ICommand AddMenuCommand { get; }

    /// <summary>The view button under "+" (<see cref="ViewMenuRequested"/>), showing the current view's icon.</summary>
    public ICommand ViewMenuCommand { get; }

    public string ViewIcon => Icons.ForView(TileMode);

    /// <summary>The view menu: shows the subscriptions as <paramref name="view"/> and saves the choice.</summary>
    public void ChooseView(TileMode view)
    {
        _view = view;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
        _actions?.SetSubscriptionView(view);
    }
    public ICommand CancelAddCommand { get; }
    public ICommand ConfirmAddCommand { get; }
    public ICommand GetTokenCommand { get; }
    public ICommand OpenSearchCommand { get; }

    /// <summary>The gear at the bottom of the card (<see cref="SettingsRequested"/>).</summary>
    public ICommand OpenSettingsCommand { get; }

    public void Apply(CardSnapshot snapshot, AppState state)
    {
        var texts = state.Texts;
        var accounts = state.Accounts;
        var showAgent = snapshot.Agents.Count > 1;
        T = texts;
        DefaultFolder = state.Config.DefaultFolder;
        FolderPinned = state.Config.PinnedFolder is not null;
        _view = state.Config.SubscriptionView;
        ShowAccounts(AccountRows(snapshot, state, showAgent));
        Sessions = snapshot.Scan.Sessions.Select(s => new SessionItem(CardRows.Session(s, texts, accounts, showAgent), _rows, texts)).ToList();
        SessionCount = Sessions.Count > 0 ? Sessions.Count.ToString(CultureInfo.InvariantCulture) : "";
        var working = snapshot.Scan.Sessions.Count(s => s.Working);
        SessionSummary = texts.SessionSummary(working, snapshot.Scan.Sessions.Count - working);
        Error = snapshot.Scan.Error is null ? null : texts.ReadError;
        if (snapshot.Detailed)
        {
            Recent = snapshot.Recent.Select(r => new RecentItem(CardRows.Recent(r, texts, snapshot.Now, showAgent), _rows, texts)).ToList();
            _recentFolders = snapshot.RecentFolders;
        }

        Settings.Apply(state, Accounts.Select(item => item.Row).ToList(), snapshot.Agents, snapshot.SignedIn);
    }

    public void CloseSearch() => Searching = false;

    /// <summary>Opens the settings (the tray menu's "Settings…", the gear).</summary>
    public void OpenSettings() => SettingsOpen = true;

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
    /// Claude subscriptions, then Codex and Antigravity ones while the agent is installed: its main one once signed
    /// in, the others always (they were added on purpose). A subscription is the default when its agent is the
    /// default agent and it is that agent's default subscription.
    /// </summary>
    private static List<AccountRow> AccountRows(CardSnapshot snapshot, AppState state, bool showAgent)
    {
        var texts = state.Texts;
        var accounts = state.Accounts;
        var defaultAgent = state.Config.DefaultAgent;
        return AgentKinds.All
            .Where(agent => agent == AgentKind.Claude || snapshot.Agents.Contains(agent))
            .SelectMany(agent => accounts.Of(agent).Where(account => agent == AgentKind.Claude || !account.IsMain || snapshot.SignedIn.Contains(agent)))
            .Select(account =>
            {
                var usage = snapshot.Usage.GetValueOrDefault(account.Id);
                var plan = account.Agent == AgentKind.Claude ? account.IsMain ? snapshot.MainPlan : null : usage?.Plan;
                var isDefault = defaultAgent == account.Agent && account.Id == accounts.DefaultFor(account.Agent).Id;
                return CardRows.Account(account, plan, usage, isDefault, texts, snapshot.Now, showAgent);
            })
            .ToList();
    }

    /// <summary>Keeps the selected tile across refreshes; without one (or when it is gone) the default tile, else the first.</summary>
    private void ShowAccounts(IReadOnlyList<AccountRow> rows)
    {
        var selected = rows.FirstOrDefault(row => row.Id == _selectedAccountId) ?? rows.FirstOrDefault(row => row.IsDefault) ?? rows.FirstOrDefault();
        _selectedAccountId = selected?.Id;

        var layout = TileLayout.For(rows.Count, ViewFor(rows.Count));
        var icons = layout.Mode == TileMode.TwoRows;
        Accounts = rows.Select(row => new AccountItem(row, row.Id == _selectedAccountId, _rows, T) { Icon = icons }).ToList();
        TileRows = layout.Split(Accounts).Select(tiles => new TileRowItem(new ValueList<AccountItem>(tiles))).ToList();
        ListTiles = layout.Mode == TileMode.List ? FilterTiles(Accounts) : [];
        TileMode = layout.Mode;
        NewAgentTip = selected is null ? DefaultFolder : $"{selected.LaunchName} · {DefaultFolder}";
        LaunchName = selected?.LaunchName ?? "";
    }

    /// <summary>
    /// The chosen view, else the one the number fits; when the number has just grown past a limit of that view, the next
    /// view once, saved as the choice (<see cref="TileLayout.AutoSwitch"/>).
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

    private IReadOnlyList<AccountItem> FilterTiles(IReadOnlyList<AccountItem> tiles) =>
        tiles.Where(tile => TileLayout.Matches(tile.Row, TileQuery)).ToList();

    private void SelectAccount(string id)
    {
        _selectedAccountId = id;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
    }

    private void OpenSearch()
    {
        Search.Begin(T);
        Searching = true;
    }

    private async Task ConfirmAddAsync(ICardActions actions)
    {
        Busy = true;
        try
        {
            AddError = await actions.AddAccountAsync(AccountName, AccountToken);
            if (AddError is null)
            {
                CloseAdd();
            }
        }
        finally
        {
            AccountToken = AddError is null ? "" : AccountToken;
            Busy = false;
        }
    }
}
