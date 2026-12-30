using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Settings › Launch › Folders below the default folder: a table of the folders "New agent in" knows (the default one,
///     the last and the recent ones, the hidden ones), each with a check box to show it there (the default one always
///     shown), narrowed by a search and sorted by its folder or its last use (a header's click, again to reverse).
///     Drafted like the other pages; the card's folder menu hides one at once.
/// </summary>
public sealed partial class SettingsViewModel
{
    private const string NoDate = "—";

    private IReadOnlyDictionary<string, DateTimeOffset> _folderUses =
        new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase);

    private string? _defaultLaunchFolder;
    private string _launchFolderFilter = "";
    private IReadOnlyList<LaunchFolderRow> _launchFolderRows = [];
    private LaunchFolderSort _launchFolderSort = LaunchFolderSort.Recent;
    private IReadOnlyList<string> _recentLaunchFolders = [];
    private ICommand? _sortByFolder;
    private ICommand? _sortByUse;
    private ICommand? _toggleLaunchFolder;

    public IReadOnlyList<LaunchFolderRow> LaunchFolderRows
    {
        get => _launchFolderRows;
        private set => SetList(ref _launchFolderRows, value);
    }

    public bool HasLaunchFolderRows => LaunchFolderRows.Count > 0;

    /// <summary>The search leaves no folder.</summary>
    public bool HasNoLaunchFolderMatch => LaunchFolderRows.Count == 0 && LaunchFolderFilter.Trim().Length > 0;

    /// <summary>The table's search: folders whose path holds it, case aside.</summary>
    public string LaunchFolderFilter
    {
        get => _launchFolderFilter;
        set
        {
            if (Set(ref _launchFolderFilter, value ?? "")) UpdateLaunchFolders();
        }
    }

    /// <summary>The folder column's header mark: ▲ or ▼ while the table is sorted by it.</summary>
    public string FolderSortMark => _launchFolderSort switch
    {
        LaunchFolderSort.FolderAscending => "▲",
        LaunchFolderSort.FolderDescending => "▼",
        _ => ""
    };

    /// <summary>The folder column's header with its sort mark.</summary>
    public string FolderColumnText => $"{T.ColumnFolder} {FolderSortMark}".TrimEnd();

    /// <summary>The last-use column's header with its sort mark.</summary>
    public string UseColumnText => $"{T.ColumnLastUsed} {UseSortMark}".TrimEnd();

    /// <summary>The last-use column's header mark: ▼ newest first, ▲ oldest first.</summary>
    public string UseSortMark => _launchFolderSort switch
    {
        LaunchFolderSort.UsedNewest => "▼",
        LaunchFolderSort.UsedOldest => "▲",
        _ => ""
    };

    public ICommand SortLaunchFoldersByFolderCommand => _sortByFolder ??= new RelayCommand(() =>
        SortLaunchFolders(_launchFolderSort == LaunchFolderSort.FolderAscending
            ? LaunchFolderSort.FolderDescending
            : LaunchFolderSort.FolderAscending));

    public ICommand SortLaunchFoldersByUseCommand => _sortByUse ??= new RelayCommand(() =>
        SortLaunchFolders(_launchFolderSort == LaunchFolderSort.UsedNewest
            ? LaunchFolderSort.UsedOldest
            : LaunchFolderSort.UsedNewest));

    private ICommand ToggleLaunchFolderCommand => _toggleLaunchFolder ??= new RelayCommand<string>(folder =>
    {
        if (_defaultLaunchFolder is { } kept && FolderChoices.Same(folder, kept)) return;

        var hidden = ShownHiddenFolders;
        Change(draft => draft with { Hidden = hidden.Contains(folder) ? hidden.Show(folder) : hidden.Hide(folder) });
    });

    /// <summary>The hidden folders the page shows: the drafted ones, else the saved ones.</summary>
    private HiddenFolders ShownHiddenFolders => _draft.Hidden ?? _config?.HiddenFolders ?? HiddenFolders.None;

    /// <summary>
    ///     The recent folders "New agent in" offers and when an agent last started in each as far as the card knows (its
    ///     recent sessions on this computer).
    /// </summary>
    public void SetLaunchFolders(IReadOnlyList<string> recent, IReadOnlyDictionary<string, DateTimeOffset> uses)
    {
        if (recent.SequenceEqual(_recentLaunchFolders, FolderComparer) && uses.Count == _folderUses.Count &&
            uses.All(use => _folderUses.TryGetValue(use.Key, out var known) && known == use.Value))
            return;

        _recentLaunchFolders = recent;
        _folderUses = uses;
        UpdateLaunchFolders();
    }

    private void SortLaunchFolders(LaunchFolderSort sort)
    {
        _launchFolderSort = sort;
        Raise(nameof(FolderSortMark));
        Raise(nameof(UseSortMark));
        UpdateLaunchFolders();
    }

    private void UpdateLaunchFolders()
    {
        if (_config is not { } saved) return;

        var hidden = ShownHiddenFolders;
        var pinned = _draft.Folder is { } pin ? pin.Folder : saved.PinnedFolder;
        var config = saved with { PinnedFolder = pinned, HiddenFolders = hidden };
        var filter = LaunchFolderFilter.Trim();
        var now = DateTimeOffset.UtcNow;
        var known = FolderChoices.Known(config, _recentLaunchFolders);
        _defaultLaunchFolder = known.Count > 0 ? known[0] : null;
        var rows = known
            .Select((folder, index) =>
            {
                var used = UseOf(folder);
                return new LaunchFolderRow(folder, index == 0, index == 0 || !hidden.Contains(folder), used,
                    used is { } at ? string.Format(T.Ago, Formatting.Duration(now - at, T.Language)) : NoDate,
                    ToggleLaunchFolderCommand);
            })
            .Where(row => filter.Length == 0 || row.Folder.Contains(filter, StringComparison.OrdinalIgnoreCase));
        LaunchFolderRows = LaunchFolderSorts.Apply(rows, _launchFolderSort).ToList();
        Raise(nameof(HasLaunchFolderRows));
        Raise(nameof(HasNoLaunchFolderMatch));
        Raise(nameof(FolderColumnText));
        Raise(nameof(UseColumnText));
    }

    private DateTimeOffset? UseOf(string folder)
    {
        return _folderUses.TryGetValue(HistoryFolders.Key(folder), out var at) ? at : null;
    }
}
