using System.Windows.Input;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings' navigation, like an IDE's: the tree (sections open or closed; a search opens them all),
///     the tabs of the card (its pages without the sections), the breadcrumbs of the selected page, the links a
///     section's page lists, and back / forward through the pages shown since the settings opened.
/// </summary>
public sealed partial class SettingsViewModel
{
    private readonly IReadOnlyList<SettingsNode> _nodes;
    private readonly ICommand _select;
    private readonly ICommand _toggleSection;
    private IReadOnlyList<SettingsPageId> _back = [];
    private IReadOnlySet<SettingsPageId> _closedSections = new HashSet<SettingsPageId>();
    private IReadOnlyList<SettingsPageId> _forward = [];
    private IReadOnlyList<SettingsNavItem> _links = [];
    private IReadOnlyList<SettingsNavItem> _nav = [];
    private SettingsCrumb? _pageCrumb;
    private SettingsCrumb? _sectionCrumb;
    private SettingsPageId _selectedPage;
    private IReadOnlyList<SettingsNavItem> _tabs = [];

    /// <summary>The tree's rows (window): the pages the search left, under open sections.</summary>
    public IReadOnlyList<SettingsNavItem> Nav
    {
        get => _nav;
        private set => SetList(ref _nav, value);
    }

    /// <summary>The pages as tabs (card): the ones the search left, sections aside.</summary>
    public IReadOnlyList<SettingsNavItem> Tabs
    {
        get => _tabs;
        private set => SetList(ref _tabs, value);
    }

    /// <summary>A section's page: links to the pages under it that the search left.</summary>
    public IReadOnlyList<SettingsNavItem> Links
    {
        get => _links;
        private set => SetList(ref _links, value);
    }

    /// <summary>
    ///     The breadcrumbs as two fixed places, the section above the page (null at the top level) and the page: the tree is
    ///     two
    ///     levels deep, and in a row built from a list the GTK backend left a crumb added later unplaced, over the first one.
    /// </summary>
    public SettingsCrumb? SectionCrumb
    {
        get => _sectionCrumb;
        private set
        {
            if (Set(ref _sectionCrumb, value)) Raise(nameof(HasSectionCrumb));
        }
    }

    public SettingsCrumb? PageCrumb
    {
        get => _pageCrumb;
        private set => Set(ref _pageCrumb, value);
    }

    public bool HasSectionCrumb => SectionCrumb is not null;

    public bool CanGoBack => _back.Count > 0;

    public bool CanGoForward => _forward.Count > 0;

    public ICommand GoBackCommand { get; }

    public ICommand GoForwardCommand { get; }

    public SettingsPageId SelectedPage
    {
        get => _selectedPage;
        private set
        {
            if (Set(ref _selectedPage, value))
            {
                RaisePages();
                UpdateNav();
                if (value == SettingsPageId.Versions) RefreshVersions(false);
                if (value == SettingsPageId.Method) RefreshLaunchApps(true);
                if (value == SettingsPageId.Subscriptions) RefreshBrowsers();
                if (value == SettingsPageId.FolderSync) FolderSync.Refresh();
                if (value == SettingsPageId.Mutagen) Mutagen.Refresh();
                if (value == SettingsPageId.Memory) Memory.Refresh();
                if (value == SettingsPageId.Toolkit) Toolkit.Refresh();
            }
        }
    }

    public bool IsGroupPage => IsShown(SettingsTree.Find(_nodes, SelectedPage)?.IsGroup == true);
    public bool IsLanguagePage => IsShown(SelectedPage == SettingsPageId.Language);
    public bool IsTilesPage => IsShown(SelectedPage == SettingsPageId.Tiles);
    public bool IsSystemPage => IsShown(SelectedPage == SettingsPageId.System);
    public bool IsSubscriptionsPage => IsShown(SelectedPage == SettingsPageId.Subscriptions);
    public bool IsVersionsPage => IsShown(SelectedPage == SettingsPageId.Versions);
    public bool IsConfigurationsPage => IsShown(SelectedPage == SettingsPageId.Configurations);
    public bool IsTelemetryPage => IsShown(SelectedPage == SettingsPageId.Telemetry);
    public bool IsMachinesPage => IsShown(SelectedPage == SettingsPageId.Machines);
    public bool IsFolderSyncPage => IsShown(SelectedPage == SettingsPageId.FolderSync);
    public bool IsMutagenPage => IsShown(SelectedPage == SettingsPageId.Mutagen);
    public bool IsMemoryPage => IsShown(SelectedPage == SettingsPageId.Memory);
    public bool IsToolkitPage => IsShown(SelectedPage == SettingsPageId.Toolkit);
    public bool IsMcpPage => IsShown(SelectedPage == SettingsPageId.Mcp);
    public bool IsMethodPage => IsShown(SelectedPage == SettingsPageId.Method);
    public bool IsFoldersPage => IsShown(SelectedPage == SettingsPageId.Folders);
    public bool IsTerminalPage => IsShown(SelectedPage == SettingsPageId.Terminal);
    public bool IsTerminalAppPage => IsShown(SelectedPage == SettingsPageId.TerminalApp);
    public bool IsHistoryPage => IsShown(SelectedPage == SettingsPageId.History);
    public bool IsShortcutsPage => IsShown(SelectedPage == SettingsPageId.Shortcuts);

    private bool IsShown(bool isPage)
    {
        return HasResults && isPage;
    }

    /// <summary>A tap on a row, a tab, a link or a breadcrumb: the page shows, and its sections open.</summary>
    private void SelectPage(SettingsPageId page)
    {
        var ancestors = SettingsTree.Ancestors(_nodes, page);
        if (ancestors.Any(_closedSections.Contains)) _closedSections = _closedSections.Except(ancestors).ToHashSet();

        Navigate(page);
        UpdateNav();
    }

    /// <summary>Shows another page and remembers the one left for "back"; "forward" starts over.</summary>
    private void Navigate(SettingsPageId page)
    {
        if (page == SelectedPage) return;

        _back = [.. _back, SelectedPage];
        _forward = [];
        SelectedPage = page;
        RaiseHistory();
    }

    private void GoBack()
    {
        if (_back.Count == 0) return;

        var page = _back[^1];
        _back = _back.Take(_back.Count - 1).ToList();
        _forward = [SelectedPage, .. _forward];
        SelectedPage = page;
        RaiseHistory();
    }

    private void GoForward()
    {
        if (_forward.Count == 0) return;

        var page = _forward[0];
        _forward = _forward.Skip(1).ToList();
        _back = [.. _back, SelectedPage];
        SelectedPage = page;
        RaiseHistory();
    }

    private void ForgetHistory()
    {
        _back = [];
        _forward = [];
        RaiseHistory();
    }

    private void RaiseHistory()
    {
        Raise(nameof(CanGoBack));
        Raise(nameof(CanGoForward));
    }

    private void ToggleSection(SettingsPageId section)
    {
        _closedSections = _closedSections.Contains(section)
            ? _closedSections.Where(page => page != section).ToHashSet()
            : new HashSet<SettingsPageId>(_closedSections) { section };
        UpdateNav();
    }

    private void RaisePages()
    {
        Raise(nameof(IsGroupPage));
        Raise(nameof(IsLanguagePage));
        Raise(nameof(IsTilesPage));
        Raise(nameof(IsSystemPage));
        Raise(nameof(IsSubscriptionsPage));
        Raise(nameof(IsVersionsPage));
        Raise(nameof(IsConfigurationsPage));
        Raise(nameof(IsMachinesPage));
        Raise(nameof(IsFolderSyncPage));
        Raise(nameof(IsMutagenPage));
        Raise(nameof(IsMemoryPage));
        Raise(nameof(IsToolkitPage));
        Raise(nameof(IsMcpPage));
        Raise(nameof(IsTelemetryPage));
        Raise(nameof(IsMethodPage));
        Raise(nameof(IsFoldersPage));
        Raise(nameof(IsTerminalPage));
        Raise(nameof(IsTerminalAppPage));
        Raise(nameof(IsHistoryPage));
        Raise(nameof(IsShortcutsPage));
    }

    /// <summary>Rebuilds the tree, the tabs, the links and the breadcrumbs from the search and the selection.</summary>
    private void UpdateNav()
    {
        var kept = _match.Pages.ToHashSet();
        var searching = Query.Trim().Length > 0;
        var nodes = _nodes.Where(node => kept.Contains(node.Page)).ToList();
        Nav = nodes
            .Where(node => searching || !SettingsTree.Ancestors(_nodes, node.Page).Any(_closedSections.Contains))
            .Select(node => Item(node, searching || !_closedSections.Contains(node.Page)))
            .ToList();
        Tabs = nodes.Where(node => !node.IsGroup).Select(node => Item(node, true)).ToList();
        Links = nodes.Where(node => node.Parent == SelectedPage).Select(node => Item(node, true)).ToList();

        var path = SettingsTree.Path(_nodes, SelectedPage);

        SettingsCrumb Crumb(SettingsPageId page)
        {
            return new SettingsCrumb(page, SettingsSearch.Title(T, page), _select);
        }

        SectionCrumb = path.Count > 1 ? Crumb(path[^2]) : null;
        PageCrumb = path.Count > 0 ? Crumb(path[^1]) : null;
    }

    private SettingsNavItem Item(SettingsNode node, bool isExpanded)
    {
        var hasPages = SettingsTree.HasPages(_nodes, node.Page);
        return new SettingsNavItem(
            node.Page, SettingsSearch.Title(T, node.Page), node.Depth, node.IsGroup, hasPages, isExpanded,
            node.Page == SelectedPage,
            _select, hasPages ? _toggleSection : _select)
        {
            HasMark = IsMarked(node.Page, isExpanded)
        };
    }
}