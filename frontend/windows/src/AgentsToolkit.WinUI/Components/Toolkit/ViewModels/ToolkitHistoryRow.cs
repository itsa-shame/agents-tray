using System.Windows.Input;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>A recorded change in a list of the history: when, what made it, and the entries it touched.</summary>
public sealed class ToolkitHistoryRow : ObservableObject
{
    public string Id { get; }

    /// <summary>"18.12 10:15".</summary>
    public string When { get; }

    /// <summary>"Changed in a subscription · from Main (Claude)".</summary>
    public string Title { get; }

    /// <summary>"skill review — changed"; empty for the toolkit turned off.</summary>
    public string Entries { get; }

    public bool HasEntries => Entries.Length > 0;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    /// <summary><c>toolkit-change:&lt;id&gt;</c> in the sheet, <c>toolkit-history-row:&lt;id&gt;</c> on the page under it.</summary>
    public string AutomationId { get; }

    public ICommand SelectCommand { get; }

    /// <summary>The prefix of a row's id in the history's sheet.</summary>
    public const string SheetPrefix = "toolkit-change:";

    /// <summary>The prefix of a row's id on the Toolkit page.</summary>
    public const string PagePrefix = "toolkit-history-row:";

    private bool _isSelected;

    public ToolkitHistoryRow(Texts t, ToolkitHistoryRecordInfo record, Func<string, string> folderName,
        Action<ToolkitHistoryRow> select, string prefix = SheetPrefix)
    {
        Id = record.Id;
        AutomationId = prefix + record.Id;
        When = ToolkitHistoryWords.When(record.Time);
        Title = ToolkitHistoryWords.Title(t, record, folderName);
        Entries = ToolkitHistoryWords.Entries(t, record.Entries);
        SelectCommand = new RelayCommand(() => select(this));
    }
}
