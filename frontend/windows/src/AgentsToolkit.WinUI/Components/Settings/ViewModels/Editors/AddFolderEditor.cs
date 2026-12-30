using System.Windows.Input;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     A new subscription's form (under the agent's table, and in the Add subscription window): its name, what its
///     folder starts with (copied from the master; only the items that folder has are offered), the other
///     subscriptions of the machine whose skills, rules and MCP servers it takes too (any agent, none ticked at first;
///     docs/shared-memory/PLAN.md, T7) with what that would copy, the switch that connects it to the common memory,
///     and the agent's texts: title, help and, for Antigravity, the risk to the account.
/// </summary>
public sealed class AddFolderEditor : ObservableObject
{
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

    /// <summary>The form has the common memory's switch (a subscription of this computer).</summary>
    public bool ShowMemory
    {
        get => _showMemory;
        private set => Set(ref _showMemory, value);
    }

    /// <summary>The new subscription is connected to the common memory; ticked at first.</summary>
    public bool ConnectMemory
    {
        get => _connectMemory;
        private set => Set(ref _connectMemory, value);
    }

    /// <summary>The form has the shared toolkit's switch: the toolkit is on.</summary>
    public bool ShowToolkit
    {
        get => _showToolkit;
        private set => Set(ref _showToolkit, value);
    }

    /// <summary>The new subscription is connected to the shared toolkit; ticked at first.</summary>
    public bool ConnectToolkit
    {
        get => _connectToolkit;
        private set => Set(ref _connectToolkit, value);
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

    public ICommand ToggleMemoryCommand { get; }

    public ICommand ToggleToolkitCommand { get; }

    private bool _busy;
    private IReadOnlyList<SeedChoice> _choices = [];
    private bool _connectMemory = true;
    private bool _connectToolkit = true;
    private string? _error;
    private string _master = "";
    private string _name = "";
    private bool _showMemory;
    private bool _showToolkit;
    private (string Title, string Help, string Warning, string CopyField, string Nothing) _texts = ("", "", "", "", "");

    public AddFolderEditor(Func<Task> confirm, Action cancel)
    {
        ConfirmCommand = new RelayCommand(() => _ = confirm(), () => !Busy);
        CancelCommand = new RelayCommand(cancel);
        ToggleMemoryCommand = new RelayCommand(() => ConnectMemory = !ConnectMemory);
        ToggleToolkitCommand = new RelayCommand(() => ConnectToolkit = !ConnectToolkit);
    }

    /// <summary>
    ///     An empty form for <paramref name="agent" /> offering <paramref name="choices" />, which are copied from the
    ///     master <paramref name="master" /> (its name).
    /// </summary>
    /// <param name="showMemory">The subscription is this computer's: it has the common memory's switch.</param>
    /// <param name="showToolkit">The shared toolkit is on: the form has its switch.</param>
    public void Reset(AgentKind agent, Texts texts, IReadOnlyList<SeedChoice> choices, string master = "",
        bool showMemory = false, bool showToolkit = false)
    {
        Agent = agent;
        Name = "";
        Error = null;
        Choices = choices;
        ShowMemory = showMemory;
        ConnectMemory = true;
        ShowToolkit = showToolkit;
        ConnectToolkit = true;
        _master = master;
        Raise(nameof(Agent));
        ShowTexts(texts);
    }

    /// <summary>Other choices for the same form (asked again after its toolkit switch moved); the rest is kept.</summary>
    public void ShowChoices(IReadOnlyList<SeedChoice> choices)
    {
        Choices = choices;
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
