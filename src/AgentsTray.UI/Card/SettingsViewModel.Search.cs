using System.Windows.Input;
using AgentsTray.Core.Presentation;
using AgentsTray.UI.Design;

namespace AgentsTray.UI.Card;

/// <summary>A page in the settings' navigation: its icon and title, the accent bar when selected.</summary>
public sealed record SettingsNavItem(SettingsPageId Page, string Title, string Icon, bool IsSelected, ICommand Select);

/// <summary>Which sections a search marks (their titles get the accent area behind them).</summary>
public sealed record SettingsHighlight(bool Language, bool DataFolder, bool Subscriptions, bool DefaultFolder, bool Terminal, bool Shortcuts)
{
    public static SettingsHighlight From(IReadOnlySet<string> keys) => new(
        keys.Contains(SettingsKeys.Language),
        keys.Contains(SettingsKeys.DataFolder),
        keys.Contains(SettingsKeys.Subscriptions),
        keys.Contains(SettingsKeys.DefaultFolder),
        keys.Contains(SettingsKeys.Terminal),
        keys.Contains(SettingsKeys.Shortcuts));
}

/// <summary>
/// The settings' navigation and search: typing keeps only the pages with a hit (SettingsSearch), moves to
/// the first of them when the selected one has none, and marks the hits on the page.
/// </summary>
public sealed partial class SettingsViewModel
{
    private readonly IReadOnlyList<SettingsPageId> _pages;
    private readonly ICommand _select;
    private string _query = "";
    private SettingsMatch _match = new([], new HashSet<string>());
    private SettingsPageId _selectedPage = SettingsPageId.General;
    private IReadOnlyList<SettingsNavItem> _nav = [];
    private SettingsHighlight _highlight = SettingsHighlight.From(new HashSet<string>());

    /// <summary>The search box; filters on every change.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? ""))
            {
                UpdateSearch();
            }
        }
    }

    public IReadOnlyList<SettingsNavItem> Nav { get => _nav; private set => SetList(ref _nav, value); }

    public SettingsPageId SelectedPage
    {
        get => _selectedPage;
        private set
        {
            if (Set(ref _selectedPage, value))
            {
                Raise(nameof(PageTitle));
                Raise(nameof(IsGeneralPage));
                Raise(nameof(IsAgentsPage));
                Raise(nameof(IsFoldersPage));
                Raise(nameof(IsTerminalPage));
                Raise(nameof(IsShortcutsPage));
                UpdateNav();
            }
        }
    }

    public string PageTitle => SettingsSearch.Title(T, SelectedPage);

    public bool IsGeneralPage => HasResults && SelectedPage == SettingsPageId.General;
    public bool IsAgentsPage => HasResults && SelectedPage == SettingsPageId.Agents;
    public bool IsFoldersPage => HasResults && SelectedPage == SettingsPageId.Folders;
    public bool IsTerminalPage => HasResults && SelectedPage == SettingsPageId.Terminal;
    public bool IsShortcutsPage => HasResults && SelectedPage == SettingsPageId.Shortcuts;

    /// <summary>The search left at least one page.</summary>
    public bool HasResults => _match.Pages.Count > 0;

    public bool HasNoResults => !HasResults;

    public SettingsHighlight Highlight { get => _highlight; private set => Set(ref _highlight, value); }

    private static string IconOf(SettingsPageId page) => page switch
    {
        SettingsPageId.General => Icons.Settings,
        SettingsPageId.Agents => Icons.Agent,
        SettingsPageId.Folders => Icons.Folder,
        SettingsPageId.Terminal => Icons.Terminal,
        _ => Icons.Keyboard,
    };

    /// <summary>Runs the search over what the pages show now, then rebuilds the navigation and the marked rows.</summary>
    private void UpdateSearch()
    {
        var agents = _tiles.Select(tile => (tile.Id, tile.LaunchName)).ToList();
        var index = SettingsSearch.Index(T, _pages, agents, _config?.Hotkeys ?? Core.Config.Hotkeys.None);
        var hadResults = HasResults;
        _match = SettingsSearch.Match(_pages, index, Query);
        Highlight = SettingsHighlight.From(_match.Keys);
        if (_match.Pages.Count > 0 && !_match.Pages.Contains(SelectedPage))
        {
            SelectedPage = _match.Pages[0];
        }

        if (hadResults != HasResults)
        {
            Raise(nameof(HasResults));
            Raise(nameof(HasNoResults));
        }

        Raise(nameof(PageTitle));
        Raise(nameof(IsGeneralPage));
        Raise(nameof(IsAgentsPage));
        Raise(nameof(IsFoldersPage));
        Raise(nameof(IsTerminalPage));
        Raise(nameof(IsShortcutsPage));
        UpdateNav();
        UpdateSubscriptions();
        UpdateHotkeys();
    }

    private void UpdateNav() =>
        Nav = _match.Pages.Select(page => new SettingsNavItem(page, SettingsSearch.Title(T, page), IconOf(page), page == SelectedPage, _select)).ToList();
}
