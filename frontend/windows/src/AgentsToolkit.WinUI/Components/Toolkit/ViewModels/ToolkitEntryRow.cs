using System.Windows.Input;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Components.Toolkit.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>An entry of the change open in the history's sheet: what happened to it and its diff.</summary>
public sealed class ToolkitEntryRow : ObservableObject
{
    /// <summary><c>kind/name</c>, as the backend names it.</summary>
    public string Key { get; }

    /// <summary>"skill review — changed".</summary>
    public string Title { get; }

    public bool CanRestore { get; }

    /// <summary>An undo of the change puts this entry back.</summary>
    public bool InUndo { get; }

    public IReadOnlyList<ToolkitDiffRow> Lines { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    /// <summary><c>toolkit-change-entry:&lt;kind&gt;/&lt;name&gt;</c>.</summary>
    public string AutomationId => $"toolkit-change-entry:{Key}";

    public ICommand SelectCommand { get; }

    private bool _isSelected;

    public ToolkitEntryRow(Texts t, ToolkitEntryChangeInfo entry, Action<ToolkitEntryRow> select)
    {
        Key = ToolkitKeys.Of(entry.Kind, entry.Name);
        Title = ToolkitHistoryWords.Entry(t, entry.Kind, entry.Name, entry.Change);
        CanRestore = entry.CanRestore;
        InUndo = entry.InUndo;
        Lines = ToolkitHistoryWords.Lines(t, entry.Texts);
        SelectCommand = new RelayCommand(() => select(this));
    }
}
