using System.Windows.Input;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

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

    /// <summary>The machine's subscriptions to take skills, rules and MCP servers from.</summary>
    public IReadOnlyList<SourceChoice> Sources
    {
        get => _sources;
        private set
        {
            if (SetList(ref _sources, value)) Raise(nameof(HasSources));
        }
    }

    public bool HasSources => Sources.Count > 0;

    /// <summary>The ticked sources' ids, in the order listed: of two entries of one name the first one's is taken.</summary>
    public IReadOnlyList<string> ChosenSources =>
        Sources.Where(source => source.IsChecked).Select(source => source.Id).ToList();

    /// <summary>What the ticked sources would copy, a change to a line with its notes under it; empty for nothing.</summary>
    public string SourcesPreview => _sourceLines is null ? "" : string.Join(Environment.NewLine, _sourceLines);

    public bool HasSourcesPreview => _sourceLines is { Count: > 0 };

    /// <summary>The preview came, and the ticked sources have nothing the new folder would take.</summary>
    public bool ShowSourcesNothing => _sourceLines is { Count: 0 };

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

    private readonly Func<AgentKind, IReadOnlyList<string>, Task<IReadOnlyList<string>?>>? _preview;
    private bool _busy;
    private IReadOnlyList<SeedChoice> _choices = [];
    private bool _connectMemory = true;
    private string? _error;
    private string _master = "";
    private string _name = "";
    private int _previewAsked;
    private bool _showMemory;
    private IReadOnlyList<string>? _sourceLines;
    private IReadOnlyList<SourceChoice> _sources = [];
    private (string Title, string Help, string Warning, string CopyField, string Nothing) _texts = ("", "", "", "", "");

    /// <param name="preview">
    ///     What the sources (their ids) would copy into a new subscription of the agent, worded a change to a line; null
    ///     when it cannot be told. Without one the form lists no preview.
    /// </param>
    public AddFolderEditor(Func<Task> confirm, Action cancel,
        Func<AgentKind, IReadOnlyList<string>, Task<IReadOnlyList<string>?>>? preview = null)
    {
        _preview = preview;
        ConfirmCommand = new RelayCommand(() => _ = confirm(), () => !Busy);
        CancelCommand = new RelayCommand(cancel);
        ToggleMemoryCommand = new RelayCommand(() => ConnectMemory = !ConnectMemory);
    }

    /// <summary>
    ///     An empty form for <paramref name="agent" /> offering <paramref name="choices" />, which are copied from the
    ///     master <paramref name="master" /> (its name), and the machine's subscriptions as <paramref name="sources" />
    ///     (each an id and the text of its check box).
    /// </summary>
    /// <param name="showMemory">The subscription is this computer's: it has the common memory's switch.</param>
    public void Reset(AgentKind agent, Texts texts, IReadOnlyList<SeedChoice> choices, string master = "",
        IReadOnlyList<(string Id, string Text)>? sources = null, bool showMemory = false)
    {
        Agent = agent;
        Name = "";
        Error = null;
        Choices = choices;
        Sources = (sources ?? []).Select(source => new SourceChoice(source.Id, source.Text, PreviewSources)).ToList();
        ShowMemory = showMemory;
        ConnectMemory = true;
        _master = master;
        ShowSourceLines(null);
        Raise(nameof(Agent));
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
        if (ChosenSources.Count > 0) PreviewSources();
    }

    private void PreviewSources()
    {
        _ = PreviewSourcesAsync();
    }

    /// <summary>Asks what the ticked sources would copy; an answer to an earlier set of ticks is dropped.</summary>
    private async Task PreviewSourcesAsync()
    {
        var asked = ++_previewAsked;
        var chosen = ChosenSources;
        if (chosen.Count == 0 || _preview is null)
        {
            ShowSourceLines(null);
            return;
        }

        var lines = await _preview(Agent, chosen);
        if (asked == _previewAsked) ShowSourceLines(lines);
    }

    private void ShowSourceLines(IReadOnlyList<string>? lines)
    {
        _sourceLines = lines;
        Raise(nameof(SourcesPreview));
        Raise(nameof(HasSourcesPreview));
        Raise(nameof(ShowSourcesNothing));
    }
}
