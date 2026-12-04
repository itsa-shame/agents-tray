using System.Windows.Input;
using AgentsTray.Domain.Config;

namespace AgentsTray.UI.Card;

/// <summary>
///     A row of the history's project folders: pinned (its tab first), shown (unticked = hidden from the history),
///     the folder.
/// </summary>
public sealed record HistoryFolderRow(
    string Folder,
    bool IsPinned,
    bool IsShown,
    ICommand TogglePin,
    ICommand ToggleShown);

/// <summary>
///     The session history page: a table of project folders (the pinned and hidden ones, the recent ones, every folder the
///     history read, and folders added here) with a check box to pin a folder's tab and one to show it. Drafted like the
///     other pages; a history tab's menu saves at once.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly StringComparer FolderComparer = StringComparer.OrdinalIgnoreCase;
    private ICommand? _addHistoryFolder;
    private IReadOnlyList<string> _addedFolders = [];
    private IReadOnlyList<HistoryFolderRow> _historyRows = [];
    private IReadOnlyList<string> _knownFolders = [];

    private ICommand? _toggleFolderPin;
    private ICommand? _toggleFolderShown;

    public IReadOnlyList<HistoryFolderRow> HistoryRows
    {
        get => _historyRows;
        private set => SetList(ref _historyRows, value);
    }

    public bool HasHistoryRows => HistoryRows.Count > 0;

    public bool HasNoHistoryRows => !HasHistoryRows;

    /// <summary>"Add folder…": a folder the history has not read yet, to pin or hide ahead.</summary>
    public ICommand AddHistoryFolderCommand => _addHistoryFolder ??= new Command(() => _ = AddHistoryFolderAsync());

    private ICommand ToggleFolderPinCommand => _toggleFolderPin ??= new Command<string>(folder =>
    {
        var history = ShownHistory;
        ChangeHistory(history.IsPinned(folder) ? history.Unpin(folder) : history.Pin(folder));
    });

    private ICommand ToggleFolderShownCommand => _toggleFolderShown ??= new Command<string>(folder =>
    {
        var history = ShownHistory;
        ChangeHistory(history.IsHidden(folder) ? history.Show(folder) : history.Hide(folder));
    });

    /// <summary>The pinned and hidden folders the page shows: the drafted ones, else the saved ones.</summary>
    private HistoryFolders ShownHistory => _draft.History ?? _config?.History ?? HistoryFolders.None;

    /// <summary>The recent folders and those the history read: the table offers them besides the pinned and hidden ones.</summary>
    public void SetKnownFolders(IReadOnlyList<string> folders)
    {
        if (folders.SequenceEqual(_knownFolders, FolderComparer)) return;

        _knownFolders = folders;
        UpdateHistory();
    }

    private void ChangeHistory(HistoryFolders history)
    {
        Change(draft => draft with { History = history });
    }

    private async Task AddHistoryFolderAsync()
    {
        if (await _actions.PickFolderAsync() is { } folder)
        {
            _addedFolders = [.. _addedFolders, HistoryFolders.Key(folder)];
            UpdateHistory();
        }
    }

    private void UpdateHistory()
    {
        var history = ShownHistory;
        HistoryRows = history.Pinned
            .Concat(history.Hidden)
            .Concat(_addedFolders)
            .Concat(_knownFolders)
            .Select(HistoryFolders.Key)
            .Distinct(FolderComparer)
            .Select(folder => new HistoryFolderRow(folder, history.IsPinned(folder), !history.IsHidden(folder),
                ToggleFolderPinCommand,
                ToggleFolderShownCommand))
            .ToList();
        Raise(nameof(HasHistoryRows));
        Raise(nameof(HasNoHistoryRows));
    }
}