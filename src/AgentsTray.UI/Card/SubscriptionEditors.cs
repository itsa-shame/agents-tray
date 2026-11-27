using System.Windows.Input;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Text;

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

/// <summary>One check box of a new subscription's form: an item to copy from the agent's main folder (checked at first).</summary>
public sealed class SeedChoice : ObservableObject
{
    private bool _isChecked = true;

    public SeedChoice(SeedItem item, string text)
    {
        Item = item;
        Text = text;
        ToggleCommand = new Command(() => IsChecked = !IsChecked);
    }

    public SeedItem Item { get; }

    public string Text { get; }

    public bool IsChecked { get => _isChecked; set => Set(ref _isChecked, value); }

    public ICommand ToggleCommand { get; }
}

/// <summary>
/// A new Codex or Antigravity subscription's form, under the agent's table: its name, what its folder starts
/// with (copied from the main one; only the items that folder has are offered), and the agent's texts:
/// title, help and, for Antigravity, the risk to the account.
/// </summary>
public sealed class AddFolderEditor : ObservableObject
{
    private string _name = "";
    private string? _error;
    private bool _busy;
    private AgentKind _agent = AgentKind.Codex;
    private (string Title, string Help, string Warning, string CopyField, string Nothing) _texts = ("", "", "", "", "");
    private IReadOnlyList<SeedChoice> _choices = [];

    public AddFolderEditor(Func<Task> confirm, Action cancel)
    {
        ConfirmCommand = new Command(() => _ = confirm(), () => !Busy);
        CancelCommand = new Command(cancel);
    }

    /// <summary>The agent the form adds a subscription for.</summary>
    public AgentKind Agent => _agent;

    public string Title => _texts.Title;

    public string Help => _texts.Help;

    /// <summary>The risk of adding one (Antigravity); empty for none.</summary>
    public string Warning => _texts.Warning;

    public bool HasWarning => Warning.Length > 0;

    public string CopyField => _texts.CopyField;

    public string NothingText => _texts.Nothing;

    public string Name { get => _name; set => Set(ref _name, value ?? ""); }

    public IReadOnlyList<SeedChoice> Choices
    {
        get => _choices;
        private set
        {
            if (SetList(ref _choices, value))
            {
                Raise(nameof(HasChoices));
                Raise(nameof(HasNoChoices));
            }
        }
    }

    public bool HasChoices => Choices.Count > 0;

    public bool HasNoChoices => !HasChoices;

    /// <summary>The checked items, in the order offered.</summary>
    public IReadOnlyList<SeedItem> Chosen => Choices.Where(choice => choice.IsChecked).Select(choice => choice.Item).ToList();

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

    /// <summary>An empty form for <paramref name="agent"/> offering <paramref name="choices"/>.</summary>
    public void Reset(AgentKind agent, Texts texts, IReadOnlyList<SeedChoice> choices)
    {
        _agent = agent;
        _texts = texts.FolderForm(agent);
        Name = "";
        Error = null;
        Choices = choices;
        Raise(nameof(Agent));
        Raise(nameof(Title));
        Raise(nameof(Help));
        Raise(nameof(Warning));
        Raise(nameof(HasWarning));
        Raise(nameof(CopyField));
        Raise(nameof(NothingText));
    }
}
