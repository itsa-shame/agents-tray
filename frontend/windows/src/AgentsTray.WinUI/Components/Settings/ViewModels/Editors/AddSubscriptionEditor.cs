using System.Windows.Input;
using AgentsTray.WinUI.Common;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>A new Claude subscription's form, under the Claude group: name and setup token, as in the card.</summary>
public sealed class AddSubscriptionEditor : ObservableObject
{
    private bool _busy;
    private string? _error;
    private string _name = "";
    private string _token = "";

    public AddSubscriptionEditor(Func<Task> confirm, Action cancel, Action getToken)
    {
        ConfirmCommand = new RelayCommand(() => _ = confirm(), () => !Busy);
        CancelCommand = new RelayCommand(cancel);
        GetTokenCommand = new RelayCommand(getToken);
    }

    public string Name
    {
        get => _name;
        set => Set(ref _name, value ?? "");
    }

    /// <summary>The token being typed; cleared whenever the form closes or the subscription was added.</summary>
    public string Token
    {
        get => _token;
        set => Set(ref _token, value ?? "");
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
            if (Set(ref _busy, value)) ((RelayCommand)ConfirmCommand).RaiseCanExecuteChanged();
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