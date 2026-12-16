using System.Windows.Input;
using AgentsTray.WinUI.Common;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     One check box of a new subscription's sources: an existing subscription of the machine, of any agent, whose
///     skills, rules and MCP servers the new folder takes (docs/shared-memory/PLAN.md, T7). None is ticked at first.
/// </summary>
public sealed class SourceChoice : ObservableObject
{
    /// <summary>The subscription's id on its machine.</summary>
    public string Id { get; }

    /// <summary>"Work (Codex)".</summary>
    public string Text { get; }

    public bool IsChecked
    {
        get => _isChecked;
        private set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }

    private bool _isChecked;

    public SourceChoice(string id, string text, Action toggled)
    {
        Id = id;
        Text = text;
        ToggleCommand = new RelayCommand(() =>
        {
            IsChecked = !IsChecked;
            toggled();
        });
    }
}
