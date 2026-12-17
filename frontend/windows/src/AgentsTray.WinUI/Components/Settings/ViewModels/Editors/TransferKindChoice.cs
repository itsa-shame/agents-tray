using System.Windows.Input;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     One check box of the copy to another agent: a kind of entries. Skills, rules and MCP servers are ticked at
///     first; the instructions are not, since they replace the target's own text.
/// </summary>
public sealed class TransferKindChoice : ObservableObject
{
    public TransferKind Kind { get; }

    public string Text { get; }

    public bool IsChecked
    {
        get => _isChecked;
        private set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }

    private bool _isChecked;

    public TransferKindChoice(TransferKind kind, string text, Action toggled)
    {
        Kind = kind;
        Text = text;
        _isChecked = kind != TransferKind.Instructions;
        ToggleCommand = new RelayCommand(() =>
        {
            IsChecked = !IsChecked;
            toggled();
        });
    }
}
