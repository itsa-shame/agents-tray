using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     One check box of the import of Claude Code's notes: the notes of one type in one project. None is ticked at
///     first: old notes are a point in time, and what goes into every agent's memory is chosen.
/// </summary>
public sealed class MemoryImportRow : ObservableObject
{
    public MemoryImportGroup Group { get; }

    /// <summary>"acme-site · feedback · notes: 3, new: 2".</summary>
    public string Text { get; }

    /// <summary>The row's AutomationId: <c>memory-import:&lt;agent&gt;:&lt;project&gt;:&lt;type&gt;</c>.</summary>
    public string Id => $"memory-import:{AgentKinds.Code(Group.Agent)}:{Group.Project}:{Group.Type}";

    public bool IsChecked
    {
        get => _isChecked;
        private set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }

    private bool _isChecked;

    /// <summary>The row ticked or not, without its own click (Select all).</summary>
    public void Tick(bool ticked)
    {
        IsChecked = ticked;
    }

    public MemoryImportRow(MemoryImportGroup group, string text, Action toggled)
    {
        Group = group;
        Text = text;
        ToggleCommand = new RelayCommand(() =>
        {
            IsChecked = !IsChecked;
            toggled();
        });
    }
}
