using System.Windows.Input;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     A new Codex or Antigravity subscription's form, under the agent's table: its name, what its folder starts
///     with (copied from the main one; only the items that folder has are offered), and the agent's texts:
///     title, help and, for Antigravity, the risk to the account.
/// </summary>
public sealed class AddFolderEditor : ObservableObject
{
    private bool _busy;
    private IReadOnlyList<SeedChoice> _choices = [];
    private string? _error;
    private string _master = "";
    private string _name = "";
    private (string Title, string Help, string Warning, string CopyField, string Nothing) _texts = ("", "", "", "", "");

    public AddFolderEditor(Func<Task> confirm, Action cancel)
    {
        ConfirmCommand = new RelayCommand(() => _ = confirm(), () => !Busy);
        CancelCommand = new RelayCommand(cancel);
    }

    /// <summary>The agent the form adds a subscription for.</summary>
    public AgentKind Agent { get; private set; } = AgentKind.Codex;

    public string Title => _texts.Title;

    public string Help => _texts.Help;

    /// <summary>The risk of adding one (Antigravity); empty for none.</summary>
    public string Warning => _texts.Warning;

    public bool HasWarning => Warning.Length > 0;

    public string CopyField => _texts.CopyField;

    public string NothingText => _texts.Nothing;

    public string Name
    {
        get => _name;
        set => Set(ref _name, value ?? "");
    }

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
    public IReadOnlyList<SeedItem> Chosen =>
        Choices.Where(choice => choice.IsChecked).Select(choice => choice.Item).ToList();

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

    /// <summary>Claude: the way to a setup-token subscription instead of a folder.</summary>
    public bool CanUseToken => Agent == AgentKind.Claude;

    /// <summary>
    ///     An empty form for <paramref name="agent" /> offering <paramref name="choices" />, which are copied from the
    ///     master <paramref name="master" /> (its name).
    /// </summary>
    public void Reset(AgentKind agent, Texts texts, IReadOnlyList<SeedChoice> choices, string master = "")
    {
        Agent = agent;
        Name = "";
        Error = null;
        Choices = choices;
        _master = master;
        Raise(nameof(Agent));
        Raise(nameof(CanUseToken));
        ShowTexts(texts);
    }

    /// <summary>The language changed: the agent's texts in it, the name and the choices kept.</summary>
    public void ShowTexts(Texts texts)
    {
        var form = texts.FolderForm(Agent);
        _texts = form with { CopyField = Texts.Fill(form.CopyField, _master) };
        Raise(nameof(Title));
        Raise(nameof(Help));
        Raise(nameof(Warning));
        Raise(nameof(HasWarning));
        Raise(nameof(CopyField));
        Raise(nameof(NothingText));
    }
}