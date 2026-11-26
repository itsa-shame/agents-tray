using System.Globalization;
using System.Windows.Input;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;

namespace AgentsTray.UI.Card;

/// <summary>
/// The session search panel: a query, a tab per project folder and the matching finished sessions
/// (<see cref="SessionSearch"/>). The sessions are read once when the panel opens; typing and
/// switching tabs only filter them.
/// </summary>
public sealed class SessionSearchViewModel : ObservableObject
{
    /// <summary>Rows the panel lists at most; the rest is counted below them.</summary>
    public const int MaxResults = 30;

    private readonly RowCommands _rows;
    private IReadOnlyList<RecentSession> _sessions = [];
    private Texts _texts;
    private DateTimeOffset _now;
    private bool _showAgent;
    private string? _folder;
    private string _query = "";
    private IReadOnlyList<SearchTabItem> _tabs = [];
    private IReadOnlyList<RecentItem> _results = [];
    private string _moreText = "";
    private string? _error;
    private bool _loading;

    public SessionSearchViewModel(RowCommands rows, Texts texts, Action close)
    {
        _rows = rows;
        _texts = texts;
        SelectTabCommand = new Command<string?>(folder =>
        {
            _folder = folder;
            Update();
        });
        CloseCommand = new Command(close);
    }

    public Texts T { get => _texts; private set => Set(ref _texts, value); }

    /// <summary>Filters on every change; the terms are matched as the user types.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? ""))
            {
                Update();
            }
        }
    }

    public IReadOnlyList<SearchTabItem> Tabs { get => _tabs; private set => SetList(ref _tabs, value); }

    public IReadOnlyList<RecentItem> Results
    {
        get => _results;
        private set
        {
            if (SetList(ref _results, value))
            {
                Raise(nameof(HasNoResults));
            }
        }
    }

    public bool IsLoading
    {
        get => _loading;
        private set
        {
            if (Set(ref _loading, value))
            {
                Raise(nameof(HasNoResults));
            }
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

    /// <summary>"N more — narrow the search" when the tab has more matches than the panel lists.</summary>
    public string MoreText
    {
        get => _moreText;
        private set
        {
            if (Set(ref _moreText, value))
            {
                Raise(nameof(HasMore));
            }
        }
    }

    public bool HasMore => MoreText.Length > 0;

    public ICommand SelectTabCommand { get; }

    public ICommand CloseCommand { get; }

    /// <summary>Starts over: an empty query on every folder, while the sessions are read.</summary>
    public void Begin(Texts texts)
    {
        T = texts;
        _sessions = [];
        _folder = null;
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
        Update();
    }

    public void Fail(string error)
    {
        IsLoading = false;
        Error = error;
    }

    private void Update()
    {
        var view = SessionSearch.View(_sessions, _query, _folder, MaxResults, T.SearchAll);
        Tabs = IsLoading
            ? []
            : view.Tabs.Select(tab => new SearchTabItem(tab.Folder, tab.Label, tab.Count.ToString(CultureInfo.InvariantCulture), tab.IsSelected, SelectTabCommand)).ToList();
        Results = view.Results.Select(session => new RecentItem(CardRows.Recent(session, T, _now, _showAgent), _rows, T)).ToList();
        var hidden = view.Total - view.Results.Count;
        MoreText = hidden > 0 ? string.Format(CultureInfo.CurrentCulture, T.SearchMore, hidden) : "";
    }
}
