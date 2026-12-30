using System.Globalization;
using System.Windows.Input;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Components.Card.ViewModels;
using AgentsToolkit.WinUI.Components.History.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.History.ViewModels;

/// <summary>
///     The session search panel: a query, a tab per project folder (pinned ones first, hidden ones left out) and the
///     matching finished sessions in pages (<see cref="SessionSearch" />). The sessions are read once when the panel
///     opens; typing, switching tabs and turning pages only filter them.
/// </summary>
public sealed class SessionSearchViewModel : ObservableObject
{
    /// <summary>Rows a page lists.</summary>
    public const int PageSize = 30;

    private readonly ICommand _goToPage;

    private readonly RowCommands _rows;
    private readonly ICommand _tabMenu;
    private AccountsState? _accounts;
    private RecentPlaces _places = RecentPlaces.None;
    private string? _error;
    private string? _folder;
    private HistoryFolders _folders = HistoryFolders.None;
    private bool _loading;
    private DateTimeOffset _now;
    private int _page;
    private int _pageCount = 1;
    private IReadOnlyList<PagerItem> _pages = [];
    private PinnedSessions _pins = PinnedSessions.None;
    private string _query = "";
    private string _rangeText = "";
    private IReadOnlyList<RecentItem> _results = [];
    private IReadOnlyList<RecentSession> _sessions = [];
    private bool _showAgent;
    private IReadOnlyList<SearchTabItem> _tabs = [];
    private Texts _texts;

    public SessionSearchViewModel(RowCommands rows, Texts texts, Action close)
    {
        _rows = rows;
        _texts = texts;
        SelectTabCommand = new RelayCommand<string?>(folder =>
        {
            _folder = folder;
            _page = 0;
            Update();
        });
        _goToPage = new RelayCommand<int>(GoToPage);
        _tabMenu = new RelayCommand<string?>(folder =>
        {
            if (folder is not null) TabMenuRequested?.Invoke(this, folder);
        });
        PreviousPageCommand = new RelayCommand(() => GoToPage(_page - 1));
        NextPageCommand = new RelayCommand(() => GoToPage(_page + 1));
        CloseCommand = new RelayCommand(close);
    }

    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>Filters on every change, from the first page; the terms are matched as the user types.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? ""))
            {
                _page = 0;
                Update();
            }
        }
    }

    public IReadOnlyList<SearchTabItem> Tabs
    {
        get => _tabs;
        private set => SetList(ref _tabs, value);
    }

    public IReadOnlyList<RecentItem> Results
    {
        get => _results;
        private set
        {
            if (SetList(ref _results, value)) Raise(nameof(HasNoResults));
        }
    }

    /// <summary>The page numbers under the results (gaps as "…"); empty with one page.</summary>
    public IReadOnlyList<PagerItem> Pages
    {
        get => _pages;
        private set
        {
            if (SetList(ref _pages, value)) Raise(nameof(HasPages));
        }
    }

    public bool HasPages => Pages.Count > 1;

    public bool CanGoToPreviousPage => _page > 0;

    public bool CanGoToNextPage => _page < _pageCount - 1;

    /// <summary>"31–60 of 245" under the results; empty without results.</summary>
    public string RangeText
    {
        get => _rangeText;
        private set => Set(ref _rangeText, value);
    }

    public bool IsLoading
    {
        get => _loading;
        private set
        {
            if (Set(ref _loading, value)) Raise(nameof(HasNoResults));
        }
    }

    public bool HasNoResults => !IsLoading && Error is null && Results.Count == 0;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value))
            {
                Raise(nameof(HasError));
                Raise(nameof(HasNoResults));
            }
        }
    }

    public bool HasError => Error is not null;

    /// <summary>Every project folder of the sessions read, newest first (the settings list them to pin or hide).</summary>
    public IReadOnlyList<string> Folders { get; private set; } = [];

    public ICommand SelectTabCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand CloseCommand { get; }

    /// <summary>A right click on a folder's tab: its menu (pin or unpin, hide, the history settings).</summary>
    public event EventHandler<string>? TabMenuRequested;

    /// <summary>Another page is shown: the view scrolls the results back to the top.</summary>
    public event EventHandler? PageChanged;

    /// <summary>Folders read for the first time (the settings' history page lists them).</summary>
    public event EventHandler? FoldersRead;

    /// <summary>Whether a folder is pinned now (the tab menu offers pin or unpin).</summary>
    public bool IsPinned(string folder)
    {
        return _folders.IsPinned(folder);
    }

    /// <summary>Starts over: an empty query on every folder, the first page, while the sessions are read.</summary>
    public void Begin(Texts texts)
    {
        T = texts;
        _sessions = [];
        _folder = null;
        _page = 0;
        _query = "";
        Raise(nameof(Query));
        Error = null;
        IsLoading = true;
        Update();
    }

    public void Load(IReadOnlyList<RecentSession> sessions, Texts texts, DateTimeOffset now, bool showAgent)
    {
        T = texts;
        _sessions = sessions;
        _now = now;
        _showAgent = showAgent;
        IsLoading = false;
        Folders = sessions.Select(session => HistoryFolders.Key(session.Cwd)).Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        FoldersRead?.Invoke(this, EventArgs.Empty);
        Update();
    }

    public void Fail(string error)
    {
        IsLoading = false;
        Error = error;
    }

    /// <summary>
    ///     The pinned and hidden folders, the pinned sessions and the subscriptions (tips name them) changed: the tabs
    ///     and rows follow.
    /// </summary>
    public void ApplyConfig(HistoryFolders folders, PinnedSessions pins, AccountsState accounts)
    {
        if (folders == _folders && pins == _pins && ReferenceEquals(accounts, _accounts)) return;

        _folders = folders;
        _pins = pins;
        _accounts = accounts;
        Update();
    }

    /// <summary>The servers and folder mappings changed: a server's rows name it and resume in the local folder.</summary>
    public void ApplyPlaces(RecentPlaces places)
    {
        if (places == _places) return;

        _places = places;
        Update();
    }

    private void GoToPage(int page)
    {
        if (page < 0 || page >= _pageCount || page == _page) return;

        _page = page;
        Update();
        PageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Update()
    {
        var view = SessionSearch.View(_sessions, _query, _folder, PageSize, T.SearchAll, _page, _folders);
        _page = view.Page;
        _pageCount = view.PageCount;
        Tabs = IsLoading
            ? []
            : view.Tabs.Select(tab => new SearchTabItem(tab.Folder, tab.Label,
                tab.Count.ToString(CultureInfo.InvariantCulture), tab.IsSelected,
                tab.IsPinned, SelectTabCommand, _tabMenu)).ToList();
        Results = view.Results
            .Select(session =>
                new RecentItem(
                    CardRows.Recent(session, T, _now, _showAgent, _pins.Contains(session.MachineId, session.SessionId), _accounts,
                        _places), _rows,
                    T)
                {
                    InHistory = true
                })
            .ToList();
        Pages = view.PageCount > 1
            ? Pager.Pages(view.Page, view.PageCount)
                .Select(page => page is { } number
                    ? new PagerItem(number, (number + 1).ToString(CultureInfo.InvariantCulture), number == view.Page,
                        false, _goToPage)
                    : new PagerItem(-1, "…", false, true, _goToPage))
                .ToList()
            : [];
        RangeText = view.Total == 0 || IsLoading
            ? ""
            : T.SearchRangeText(view.Page * PageSize + 1, view.Page * PageSize + view.Results.Count, view.Total);
        Raise(nameof(CanGoToPreviousPage));
        Raise(nameof(CanGoToNextPage));
    }
}