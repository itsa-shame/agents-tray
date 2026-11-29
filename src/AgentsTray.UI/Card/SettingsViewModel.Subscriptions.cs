using System.Windows.Input;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;
using AgentsTray.UI.Controls;

namespace AgentsTray.UI.Card;

/// <summary>
/// A row of the agents table: a subscription or login of the selected agent type with its name and plan, the
/// radio for the default, the selection the toolbar acts on, or the inline editor while it is renamed.
/// No live limits, so refreshes do not rebuild it. Only the row being renamed holds the editor: every row has the (hidden)
/// text box, and on GTK the boxes of all rows bound to one name traded its text without end (the settings hung at
/// 100 % CPU while a name was typed).
/// </summary>
public sealed record SubscriptionRow(
    string Id, string Name, string Plan, bool IsDefault, bool IsSelected, bool IsMatch, bool IsEditing,
    RenameEditor? Editor, Texts T, ICommand Choose, ICommand Select, ICommand Rename)
{
    public bool IsShown => !IsEditing;
}

/// <summary>
/// The agents page, like an IDE's table settings: a select picks the agent type (the installed ones), the
/// table lists its subscriptions. The toolbar adds ("+": a subscription in the form under the table; for Codex
/// and Antigravity the main one's sign-in first), removes and renames the selected row; a double click renames
/// too. The radio drafts the default; adding, renaming and removing happen at once (they have their own
/// confirmations). A search hit on another type's row switches the select.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly AgentKind[] AgentOrder = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    private readonly ICommand _rename;
    private readonly ICommand _selectRow;
    private readonly RenameEditor _renameEditor;
    private readonly AddSubscriptionEditor _addEditor;
    private readonly AddFolderEditor _addFolderEditor;
    private bool _addingFolder;
    private IReadOnlyList<AccountRow> _tiles = [];
    private IReadOnlyList<AgentKind> _installed = [];
    private IReadOnlyList<AgentKind> _signedIn = [];
    private IReadOnlyList<SelectOption> _agentTypes = [];
    private IReadOnlyList<SubscriptionRow> _rows = [];
    private AgentKind? _agentType;
    private string? _selectedRowId;
    private string? _renamingId;
    private bool _adding;

    /// <summary>The agent types the select offers: installed, or with a subscription saved.</summary>
    public IReadOnlyList<SelectOption> AgentTypeOptions { get => _agentTypes; private set => SetList(ref _agentTypes, value); }

    public object SelectedAgentType => ShownAgentType;

    public IReadOnlyList<SubscriptionRow> Rows { get => _rows; private set => SetList(ref _rows, value); }

    public bool HasRows => Rows.Count > 0;

    public bool HasNoRows => !HasRows;

    /// <summary>The empty table's text: nothing saved, or the agent is not signed in yet.</summary>
    public string EmptyText => IsSignedIn(ShownAgentType) ? T.NothingToShow : T.NotSignedIn;

    /// <summary>"+": another Claude subscription; for Codex and Antigravity the main one's sign-in, then more subscriptions.</summary>
    public bool CanAddRow => ShownAgentType switch
    {
        AgentKind.Claude => !_adding,
        var agent => !IsSignedIn(agent) || !ShowFolderAddForm,
    };

    public string AddTip => ShownAgentType switch
    {
        AgentKind.Claude => T.AddClaudeSubscription,
        var agent when !IsSignedIn(agent) => T.SignIn,
        AgentKind.Antigravity => T.AddAntigravitySubscription,
        _ => T.AddCodexSubscription,
    };

    public bool CanRemoveRow => SelectedTile is { CanRemove: true };

    public bool CanRenameRow => SelectedTile is { } tile && AgentKinds.HasSubscriptions(tile.Agent);

    public bool ShowAddForm => _adding && ShownAgentType == AgentKind.Claude;

    /// <summary>The form of a new Codex or Antigravity subscription, while the table shows that agent.</summary>
    public bool ShowFolderAddForm => _addingFolder && ShownAgentType == _addFolderEditor.Agent;

    /// <summary>The new Claude subscription's form under the table.</summary>
    public AddSubscriptionEditor Add => _addEditor;

    /// <summary>The new Codex or Antigravity subscription's form under the table.</summary>
    public AddFolderEditor AddFolder => _addFolderEditor;

    /// <summary>The card's "+" → Codex or Antigravity once its main subscription is signed in: the agents page with its form open.</summary>
    public void BeginAddFolder(AgentKind agent)
    {
        SelectPage(SettingsPageId.Subscriptions);
        _agentType = agent;
        _selectedRowId = null;
        StartAddFolder(agent);
    }

    public ICommand ChooseAgentTypeCommand { get; }
    public ICommand AddRowCommand { get; }
    public ICommand RemoveRowCommand { get; }
    public ICommand RenameRowCommand { get; }

    /// <summary>The type the table shows: the chosen one, else the saved default's, else the first.</summary>
    private AgentKind ShownAgentType
    {
        get
        {
            var types = AgentTypes();
            if (_agentType is { } chosen && types.Contains(chosen))
            {
                return chosen;
            }

            return Tile(SavedDefaultId ?? "")?.Agent is { } saved && types.Contains(saved) ? saved : types.FirstOrDefault(AgentKind.Claude);
        }
    }

    private AccountRow? SelectedTile => _selectedRowId is { } id && Tile(id) is { } tile && tile.Agent == ShownAgentType ? tile : null;

    /// <summary>Esc in the settings: stops a rename or an add in progress first. True when there was one.</summary>
    public bool CancelEditing()
    {
        var editing = _renamingId is not null || _adding || _addingFolder;
        CancelRename();
        CancelAdd();
        CancelAddFolder();
        return editing;
    }

    private IReadOnlyList<AgentKind> AgentTypes() =>
        AgentOrder.Where(agent => _installed.Contains(agent) || _tiles.Any(tile => tile.Agent == agent)).ToList();

    /// <summary>The agent's own login: Claude always; the main Codex or Antigravity subscription (not the others, which have folders of their own).</summary>
    private bool IsSignedIn(AgentKind agent) =>
        agent == AgentKind.Claude || _signedIn.Contains(agent) || _tiles.Any(tile => tile.Agent == agent && tile.Id == AgentKinds.LoginId(agent));

    private void ChooseAgentType(AgentKind agent)
    {
        _agentType = agent;
        _selectedRowId = null;
        CancelRename();
        CancelAdd();
        CancelAddFolder();
        UpdateSubscriptions();
    }

    private void SelectRow(string id)
    {
        _selectedRowId = id;
        UpdateSubscriptions();
    }

    /// <summary>The radio: the row is selected and its subscription or login becomes the drafted default.</summary>
    private void Choose(string id)
    {
        if (Tile(id) is { } tile)
        {
            _selectedRowId = id;
            Change(draft => draft with { Default = new DefaultChoice(tile.Id, tile.Agent) });
        }
    }

    private void AddRow()
    {
        var agent = ShownAgentType;
        if (agent == AgentKind.Claude)
        {
            StartAdd();
        }
        else if (!IsSignedIn(agent))
        {
            _actions.SignIn(agent);
        }
        else if (AgentKinds.HasFolders(agent))
        {
            StartAddFolder(agent);
        }
    }

    private void RemoveRow()
    {
        if (SelectedTile is { CanRemove: true } tile)
        {
            _ = _actions.RemoveAccountAsync(tile);
        }
    }

    private void RenameRow()
    {
        if (SelectedTile is { } tile)
        {
            StartRename(tile.Id);
        }
    }

    private void StartRename(string id)
    {
        if (Tile(id) is not { } tile || !AgentKinds.HasSubscriptions(tile.Agent))
        {
            return;
        }

        CancelAdd();
        CancelAddFolder();
        _selectedRowId = id;
        _renamingId = id;
        _renameEditor.Name = tile.Name;
        _renameEditor.Error = null;
        UpdateSubscriptions();
    }

    private void SaveRename()
    {
        if (_renamingId is not { } id)
        {
            return;
        }

        _renameEditor.Error = _actions.RenameAccount(id, _renameEditor.Name);
        if (_renameEditor.Error is null)
        {
            CancelRename();
        }
    }

    private void CancelRename()
    {
        if (_renamingId is null)
        {
            return;
        }

        _renamingId = null;
        _renameEditor.Error = null;
        UpdateSubscriptions();
    }

    private void StartAdd()
    {
        CancelRename();
        CancelAddFolder();
        _addEditor.Reset();
        _adding = true;
        UpdateSubscriptions();
    }

    private async Task ConfirmAddAsync()
    {
        _addEditor.Busy = true;
        try
        {
            _addEditor.Error = await _actions.AddAccountAsync(_addEditor.Name, _addEditor.Token);
            if (_addEditor.Error is null)
            {
                CancelAdd();
            }
        }
        finally
        {
            _addEditor.Busy = false;
        }
    }

    private void CancelAdd()
    {
        if (!_adding)
        {
            return;
        }

        _adding = false;
        _addEditor.Reset();
        UpdateSubscriptions();
    }

    /// <summary>Opens the agent's form, offering what its main folder has to copy.</summary>
    private void StartAddFolder(AgentKind agent)
    {
        CancelRename();
        CancelAdd();
        _addFolderEditor.Reset(agent, T, _actions.SeedChoices(agent).Select(item => new SeedChoice(item, T.SeedName(item))).ToList());
        _addingFolder = true;
        UpdateSubscriptions();
    }

    private async Task ConfirmAddFolderAsync()
    {
        _addFolderEditor.Busy = true;
        try
        {
            _addFolderEditor.Error = await _actions.AddFolderAccountAsync(_addFolderEditor.Agent, _addFolderEditor.Name, _addFolderEditor.Chosen);
            if (_addFolderEditor.Error is null)
            {
                CancelAddFolder();
            }
        }
        finally
        {
            _addFolderEditor.Busy = false;
        }
    }

    private void CancelAddFolder()
    {
        if (!_addingFolder)
        {
            return;
        }

        _addingFolder = false;
        _addFolderEditor.Reset(_addFolderEditor.Agent, T, []);
        UpdateSubscriptions();
    }

    private AccountRow? Tile(string id) => _tiles.FirstOrDefault(tile => tile.Id == id);

    private void UpdateSubscriptions()
    {
        if (_renamingId is { } renaming && Tile(renaming) is null)
        {
            // Removed meanwhile.
            _renamingId = null;
        }

        AgentTypeOptions = AgentTypes().Select(agent => new SelectOption(agent, AgentKinds.DisplayName(agent))).ToList();
        FollowSearch();
        var agent = ShownAgentType;
        if (_selectedRowId is { } selected && Tile(selected)?.Agent != agent)
        {
            _selectedRowId = null;
        }

        Rows = _tiles.Where(tile => tile.Agent == agent).Select(Row).ToList();
        Raise(nameof(SelectedAgentType));
        Raise(nameof(HasRows));
        Raise(nameof(HasNoRows));
        Raise(nameof(EmptyText));
        Raise(nameof(CanAddRow));
        Raise(nameof(AddTip));
        Raise(nameof(CanRemoveRow));
        Raise(nameof(CanRenameRow));
        Raise(nameof(ShowAddForm));
        Raise(nameof(ShowFolderAddForm));
    }

    /// <summary>A search that finds rows only under another agent type shows that type.</summary>
    private void FollowSearch()
    {
        var found = _tiles.Where(tile => _match.Keys.Contains(SettingsKeys.Agent(tile.Id))).Select(tile => tile.Agent).Distinct().ToList();
        if (found.Count > 0 && !found.Contains(ShownAgentType))
        {
            _agentType = found[0];
        }
    }

    /// <summary>A subscription shows its own name and the plan, or "signed in".</summary>
    private SubscriptionRow Row(AccountRow tile) => new(
        tile.Id,
        tile.Name,
        tile.PlanName.Length > 0 ? tile.PlanName : T.SignedIn,
        tile.Id == ShownDefaultId,
        tile.Id == _selectedRowId,
        _match.Keys.Contains(SettingsKeys.Agent(tile.Id)),
        IsEditing: tile.Id == _renamingId,
        tile.Id == _renamingId ? _renameEditor : null,
        T,
        _choose,
        _selectRow,
        _rename);
}
