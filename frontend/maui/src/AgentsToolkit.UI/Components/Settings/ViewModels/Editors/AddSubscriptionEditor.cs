using System.Windows.Input;
using AgentsToolkit.UI.Common;

namespace AgentsToolkit.UI.Components.Settings.ViewModels.Editors;

/// <summary>A new Claude subscription's form, under the Claude group: its name, as in the card.</summary>
public sealed class AddSubscriptionEditor : ObservableObject
{
    private bool _busy;
    private string? _error;
    private string _name = "";

    public AddSubscriptionEditor(Func<Task> confirm, Action cancel)
    {
        ConfirmCommand = new Command(() => _ = confirm(), () => !Busy);
        CancelCommand = new Command(cancel);
    }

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

    public bool Busy
    {
        get => _busy;
        set
        {
            if (Set(ref _busy, value)) ((Command)ConfirmCommand).ChangeCanExecute();
        }
    }

    public ICommand ConfirmCommand { get; }

    public ICommand CancelCommand { get; }

    public void Reset()
    {
        Name = "";
        Error = null;
    }
}