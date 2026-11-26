using System.Windows.Input;

namespace AgentsTray.UI.Card;

/// <summary>
/// The rename in progress: the edited row's text box binds to it through its item, so typing never
/// rebuilds the tree. The settings run its commands.
/// </summary>
public sealed class RenameEditor(Action save, Action cancel) : ObservableObject
{
    private string _name = "";
    private string? _error;

    public string Name { get => _name; set => Set(ref _name, value ?? ""); }

    public string? Error
    {
        get => _error;
        set
        {
            if (Set(ref _error, value))
            {
                Raise(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    public ICommand SaveCommand { get; } = new Command(save);

    public ICommand CancelCommand { get; } = new Command(cancel);
}

/// <summary>A new Claude subscription's form, under the Claude group: name and setup token, as in the card.</summary>
public sealed class AddSubscriptionEditor : ObservableObject
{
    private string _name = "";
    private string _token = "";
    private string? _error;
    private bool _busy;

    public AddSubscriptionEditor(Func<Task> confirm, Action cancel, Action getToken)
    {
        ConfirmCommand = new Command(() => _ = confirm(), () => !Busy);
        CancelCommand = new Command(cancel);
        GetTokenCommand = new Command(getToken);
    }

    public string Name { get => _name; set => Set(ref _name, value ?? ""); }

    /// <summary>The token being typed; cleared whenever the form closes or the subscription was added.</summary>
    public string Token { get => _token; set => Set(ref _token, value ?? ""); }

    public string? Error
    {
        get => _error;
        set
        {
            if (Set(ref _error, value))
            {
                Raise(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    public bool Busy
    {
        get => _busy;
        set
        {
            if (Set(ref _busy, value))
            {
                ((Command)ConfirmCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand ConfirmCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand GetTokenCommand { get; }

    public void Reset()
    {
        Name = "";
        Token = "";
        Error = null;
    }
}
