using System.Windows.Input;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     The rename in progress: the edited row's text box binds to it through its item, so typing never
///     rebuilds the tree. The settings run its commands.
/// </summary>
public sealed class RenameEditor(Action save, Action cancel) : ObservableObject
{
    private string? _error;
    private string _name = "";

    public string Name
    {
        get => _name;
        set => Set(ref _name, value ?? "");
    }

    public string? Error
    {
        get => _error;
        set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public ICommand SaveCommand { get; } = new RelayCommand(save);

    public ICommand CancelCommand { get; } = new RelayCommand(cancel);
}