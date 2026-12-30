using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings' search: typing keeps only the pages with a hit and the sections above them (SettingsSearch),
///     moves to the first hit when the selected page has none, and marks the hits on the page.
/// </summary>
public sealed partial class SettingsViewModel
{
    private SettingsHighlight _highlight = SettingsHighlight.From(new HashSet<string>());
    private SettingsMatch _match = SettingsMatch.None;
    private string _query = "";

    /// <summary>The search box; filters on every change.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? "")) UpdateSearch();
        }
    }

    /// <summary>The search left at least one page.</summary>
    public bool HasResults => _match.Pages.Count > 0;

    public bool HasNoResults => !HasResults;

    public SettingsHighlight Highlight
    {
        get => _highlight;
        private set => Set(ref _highlight, value);
    }

    /// <summary>Runs the search over what the pages show now, then rebuilds the navigation and the marked rows.</summary>
    private void UpdateSearch()
    {
        var agents = _tiles.Select(tile => (tile.Key, tile.LaunchName)).ToList();
        var index = SettingsSearch.Index(_nodes, agents, ShownHotkeys);
        var hadResults = HasResults;
        _match = SettingsSearch.Match(_nodes, index, Query);
        Highlight = SettingsHighlight.From(_match.Keys);
        if (_match.Hits.Count > 0 && !_match.Hits.Contains(SelectedPage)) Navigate(_match.Hits[0]);

        if (hadResults != HasResults)
        {
            Raise(nameof(HasResults));
            Raise(nameof(HasNoResults));
        }

        RaisePages();
        UpdateNav();
        UpdateSubscriptions();
        UpdateTiles();
        UpdateHistory();
        UpdateLaunchFolders();
        UpdateVersions();
        UpdateConfigurations();
        UpdateHotkeys();
    }
}