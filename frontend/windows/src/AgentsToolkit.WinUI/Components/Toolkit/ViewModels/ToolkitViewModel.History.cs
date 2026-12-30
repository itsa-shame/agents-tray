using System.Windows.Input;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     The page's History part (docs/toolkit-history/PLAN.md): the newest changes, read again whenever the toolkit names
///     another newest change; a row, or All changes…, opens the history's sheet; Clear history… asks first in a sheet.
/// </summary>
public sealed partial class ToolkitViewModel
{
    public IReadOnlyList<ToolkitHistoryRow> HistoryRows
    {
        get => _historyRows;
        private set => SetList(ref _historyRows, value);
    }

    public bool HasHistory => HistoryRows.Count > 0;

    public bool ShowHistoryEmpty => _historyRead && HistoryRows.Count == 0;

    public ICommand AllChangesCommand { get; }

    public ICommand ClearHistoryCommand { get; }

    /// <summary>The changes the page shows.</summary>
    public const int HistoryShown = 5;

    private IReadOnlyList<ToolkitHistoryRow> _historyRows = [];
    private string? _historyMark;
    private bool _historyRead;

    /// <summary>The history again when the toolkit names another newest change than the one shown.</summary>
    private void ShowHistoryOf(ToolkitInfo info)
    {
        if (_historyRead && info.LastChange == _historyMark) return;

        _historyMark = info.LastChange;
        ReloadHistory();
    }

    private void ReloadHistory()
    {
        _ = ReadHistoryAsync();
    }

    /// <summary>The newest changes as the backend answered them (also the screenshots' made-up history).</summary>
    public void ShowHistory(ToolkitHistoryPageInfo page)
    {
        HistoryRows = page.Records.Take(HistoryShown).Select(record =>
                new ToolkitHistoryRow(T, record, _folderName, row => OpenHistory(row.Id), ToolkitHistoryRow.PagePrefix))
            .ToList();
        _historyRead = true;
        Raise(nameof(HasHistory));
        Raise(nameof(ShowHistoryEmpty));
    }

    private async Task ReadHistoryAsync()
    {
        try
        {
            ShowHistory(await _actions.ToolkitHistoryAsync(null, HistoryShown));
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
    }

    private void OpenHistory(string? initial)
    {
        Open(new ToolkitHistorySheetViewModel(_actions, T, _folderName) { Initial = initial });
    }

    private void OpenClear()
    {
        _openSheet(new ToolkitClearSheetViewModel(_actions, T, Show));
    }
}
