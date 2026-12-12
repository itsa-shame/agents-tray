using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.Helpers;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page, like an IDE's table settings: a select picks the machine (shown once a server is added: this
///     computer or a server, decision 4: a server has its own subscriptions), a select picks the agent type (the ones
///     installed there), the table lists its subscriptions there. The toolbar adds ("+": a subscription in the form under
///     the table; for Codex and Antigravity the main one's sign-in first), removes and renames the selected row; a double
///     click renames too. The radio drafts the default (a subscription key: a server's is <c>machine/id</c>); adding,
///     renaming and removing happen at once on the machine shown (they have their own confirmations). A search hit on
///     another type's or machine's row switches the selects. A server that is not connected shows its last subscriptions
///     with a note; a change there is refused by the backend and told.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly AgentKind[] AgentOrder = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    private readonly ICommand _rename;
    private readonly RenameEditor _renameEditor;
    private readonly ICommand _selectRow;
    private bool _adding;
    private bool _addingFolder;
    private AgentKind? _agentType;
    private IReadOnlyList<SelectOption> _agentTypes = [];
    private IReadOnlyList<AgentKind> _installed = [];
    private string? _renamingKey;
    private IReadOnlyList<SubscriptionRow> _rows = [];
    private string? _selectedRowKey;
    private IReadOnlyList<AgentKind> _signedIn = [];
    private Domain.Sessions.SessionsSnapshot? _scan;
    private string? _subsMachine;
    private IReadOnlyList<AccountRow> _tiles = [];

    /// <summary>The agent types the select offers: installed on the machine shown, or with a subscription saved there.</summary>
    public IReadOnlyList<SelectOption> AgentTypeOptions
    {
        get => _agentTypes;
        private set => SetList(ref _agentTypes, value);
    }

    public object SelectedAgentType => ShownAgentType;

    /// <summary>The machine the agents page shows: <see cref="MachineIds.Local" />, or a server's id.</summary>
    public object SelectedSubscriptionsMachine => ShownSubscriptionsMachine ?? MachineIds.Local;

    public IReadOnlyList<SubscriptionRow> Rows
    {
        get => _rows;
        private set => SetList(ref _rows, value);
    }

    public bool HasRows => Rows.Count > 0;

    public bool HasNoRows => !HasRows;

    /// <summary>The empty table's text: nothing saved, or the agent is not signed in yet.</summary>
    public string EmptyText => IsSignedIn(ShownAgentType) ? T.NothingToShow : T.NotSignedIn;

    /// <summary>The machine shown is a server that is not connected: why, and that changes wait for it.</summary>
    public string SubscriptionsMachineNote => MachineNote(ShownSubscriptionsMachine);

    public bool HasSubscriptionsMachineNote => SubscriptionsMachineNote.Length > 0;

    /// <summary>"+": another Claude subscription; for Codex and Antigravity the main one's sign-in, then more subscriptions.</summary>
    public bool CanAddRow => ShownAgentType switch
    {
        AgentKind.Claude => !_adding,
        var agent => !IsSignedIn(agent) || !ShowFolderAddForm
    };

    public string AddTip => ShownAgentType switch
    {
        AgentKind.Claude => T.AddClaudeSubscription,
        var agent when !IsSignedIn(agent) => T.SignIn,
        AgentKind.Antigravity => T.AddAntigravitySubscription,
        _ => T.AddCodexSubscription
    };

    public bool CanRemoveRow => SelectedTile is { CanRemove: true };

    public bool CanRenameRow => SelectedTile is { } tile && AgentKinds.HasSubscriptions(tile.Agent);

    public bool ShowAddForm => _adding && ShownAgentType == AgentKind.Claude;

    /// <summary>The form of a new Codex or Antigravity subscription, while the table shows that agent.</summary>
    public bool ShowFolderAddForm => _addingFolder && ShownAgentType == AddFolder.Agent;

    /// <summary>The new Claude subscription's form under the table.</summary>
    public AddSubscriptionEditor Add { get; }

    /// <summary>The new Codex or Antigravity subscription's form under the table.</summary>
    public AddFolderEditor AddFolder { get; }

    public ICommand ChooseAgentTypeCommand { get; }
    public ICommand ChooseSubscriptionsMachineCommand { get; }
    public ICommand AddRowCommand { get; }
    public ICommand RemoveRowCommand { get; }
    public ICommand RenameRowCommand { get; }

    /// <summary>The type the table shows: the chosen one, else the saved default's, else the first.</summary>
    private AgentKind ShownAgentType
    {
        get
        {
            var types = AgentTypes();
            if (_agentType is { } chosen && types.Contains(chosen)) return chosen;

            return Tile(SavedDefaultId ?? "") is { } saved && saved.MachineId == ShownSubscriptionsMachine &&
                   types.Contains(saved.Agent)
                ? saved.Agent
                : types.FirstOrDefault(AgentKind.Claude);
        }
    }

    /// <summary>The server the page shows while it is stored; null for this computer.</summary>
    private string? ShownSubscriptionsMachine =>
        _subsMachine is { } id && _servers.Any(server => server.Id == id) ? id : null;

    private AccountRow? SelectedTile =>
        _selectedRowKey is { } key && Tile(key) is { } tile && tile.Agent == ShownAgentType &&
        tile.MachineId == ShownSubscriptionsMachine
            ? tile
            : null;

    /// <summary>
    ///     The card's "+" → Codex or Antigravity once its main subscription is signed in: the agents page with its form
    ///     open.
    /// </summary>
    public void BeginAddFolder(AgentKind agent)
    {
        SelectPage(SettingsPageId.Subscriptions);
        _subsMachine = null;
        _agentType = agent;
        _selectedRowKey = null;
        StartAddFolder(agent);
    }

    /// <summary>Esc in the settings: stops a rename or an add in progress first. True when there was one.</summary>
    public bool CancelEditing()
    {
        var editing = _renamingKey is not null || _adding || _addingFolder;
        CancelRename();
        CancelAdd();
        CancelAddFolder();
        return Machines.CancelEditing() || editing;
    }

    private IReadOnlyList<AgentKind> AgentTypes()
    {
        var machine = ShownSubscriptionsMachine;
        var installed = machine is null ? _installed : _scan?.InstalledOn(machine) ?? [];
        return AgentOrder.Where(agent => installed.Contains(agent) ||
                                         _tiles.Any(tile => tile.Agent == agent && tile.MachineId == machine))
            .ToList();
    }

    /// <summary>
    ///     The agent's own login on the machine shown: Claude always; the main Codex or Antigravity subscription (not the
    ///     others, which have folders of their own). This computer: its scan, or the main subscription's tile. A server:
    ///     its scan only, since a server's accounts carry every agent's main subscription, signed in or not.
    /// </summary>
    private bool IsSignedIn(AgentKind agent)
    {
        return SubscriptionRules.IsSignedIn(agent, ShownSubscriptionsMachine, _signedIn, _scan, _tiles);
    }

    private void ChooseAgentType(AgentKind agent)
    {
        _agentType = agent;
        _selectedRowKey = null;
        StopSubscriptionEdits();
        UpdateSubscriptions();
    }

    private void ChooseSubscriptionsMachine(string machineId)
    {
        _subsMachine = MachineIds.IsLocal(machineId) ? null : machineId;
        _agentType = null;
        _selectedRowKey = null;
        StopSubscriptionEdits();
        UpdateSubscriptions();
    }

    private void StopSubscriptionEdits()
    {
        CancelRename();
        CancelAdd();
        CancelAddFolder();
    }

    private void SelectRow(string key)
    {
        _selectedRowKey = key;
        UpdateSubscriptions();
    }

    /// <summary>The radio: the row is selected and its subscription or login becomes the drafted default.</summary>
    private void Choose(string key)
    {
        if (Tile(key) is { } tile)
        {
            _selectedRowKey = key;
            Change(draft => draft with { Default = new DefaultChoice(tile.Key, tile.Agent) });
        }
    }

    private void AddRow()
    {
        var agent = ShownAgentType;
        if (agent == AgentKind.Claude)
            StartAdd();
        else if (!IsSignedIn(agent))
            _actions.SignIn(ShownSubscriptionsMachine, agent);
        else if (AgentKinds.HasFolders(agent)) StartAddFolder(agent);
    }

    private void RemoveRow()
    {
        if (SelectedTile is { CanRemove: true } tile) _ = _actions.RemoveAccountAsync(tile);
    }

    private void RenameRow()
    {
        if (SelectedTile is { } tile) StartRename(tile.Key);
    }

    private void StartRename(string key)
    {
        if (Tile(key) is not { } tile || !AgentKinds.HasSubscriptions(tile.Agent)) return;

        CancelAdd();
        CancelAddFolder();
        _selectedRowKey = key;
        _renamingKey = key;
        _renameEditor.Name = tile.Name;
        _renameEditor.Error = null;
        UpdateSubscriptions();
    }

    private void SaveRename()
    {
        _ = SaveRenameAsync();
    }

    private async Task SaveRenameAsync()
    {
        if (_renamingKey is not { } key || Tile(key) is not { } tile) return;

        var error = await _actions.RenameAccountAsync(tile.MachineId, tile.Id, _renameEditor.Name);
        // The rename was left (Esc, another subscription) while the backend saved it.
        if (_renamingKey != key) return;

        _renameEditor.Error = error;
        if (error is null) CancelRename();
    }

    private void CancelRename()
    {
        if (_renamingKey is null) return;

        _renamingKey = null;
        _renameEditor.Error = null;
        UpdateSubscriptions();
    }

    private void StartAdd()
    {
        CancelRename();
        CancelAddFolder();
        Add.Reset();
        _adding = true;
        UpdateSubscriptions();
    }

    private async Task ConfirmAddAsync()
    {
        Add.Busy = true;
        try
        {
            Add.Error = await _actions.AddAccountAsync(ShownSubscriptionsMachine, Add.Name, Add.Token);
            if (Add.Error is null) CancelAdd();
        }
        finally
        {
            Add.Busy = false;
        }
    }

    private void CancelAdd()
    {
        if (!_adding) return;

        _adding = false;
        Add.Reset();
        UpdateSubscriptions();
    }

    /// <summary>Opens the agent's form, offering what its main folder on the machine shown has to copy.</summary>
    private void StartAddFolder(AgentKind agent)
    {
        _ = StartAddFolderAsync(agent);
    }

    private async Task StartAddFolderAsync(AgentKind agent)
    {
        var seeds = await _actions.SeedChoicesAsync(ShownSubscriptionsMachine, agent);
        CancelRename();
        CancelAdd();
        AddFolder.Reset(agent, T, seeds.Select(item => new SeedChoice(item, T.SeedName(item))).ToList());
        _addingFolder = true;
        UpdateSubscriptions();
    }

    private async Task ConfirmAddFolderAsync()
    {
        AddFolder.Busy = true;
        try
        {
            AddFolder.Error = await _actions.AddFolderAccountAsync(ShownSubscriptionsMachine, AddFolder.Agent,
                AddFolder.Name, AddFolder.Chosen);
            if (AddFolder.Error is null) CancelAddFolder();
        }
        finally
        {
            AddFolder.Busy = false;
        }
    }

    private void CancelAddFolder()
    {
        if (!_addingFolder) return;

        _addingFolder = false;
        AddFolder.Reset(AddFolder.Agent, T, []);
        UpdateSubscriptions();
    }

    /// <summary>A subscription by its key (its id on this computer, <c>machine/id</c> on a server).</summary>
    private AccountRow? Tile(string key)
    {
        return _tiles.FirstOrDefault(tile => tile.Key == key);
    }

    private void UpdateSubscriptions()
    {
        if (_renamingKey is { } renaming && Tile(renaming) is null)
            // Removed meanwhile.
            _renamingKey = null;

        MachineOptions = MachineChoices();
        FollowSearch();
        var agent = ShownAgentType;
        var machine = ShownSubscriptionsMachine;
        AgentTypeOptions = AgentTypes().Select(kind => new SelectOption(kind, AgentKinds.DisplayName(kind))).ToList();
        if (_selectedRowKey is { } selected &&
            (Tile(selected) is not { } row || row.Agent != agent || row.MachineId != machine))
            _selectedRowKey = null;

        Rows = _tiles.Where(tile => tile.Agent == agent && tile.MachineId == machine).Select(Row).ToList();
        Raise(nameof(SelectedAgentType));
        Raise(nameof(SelectedSubscriptionsMachine));
        Raise(nameof(SubscriptionsMachineNote));
        Raise(nameof(HasSubscriptionsMachineNote));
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

    /// <summary>A search that finds rows only under another agent type or machine shows that one.</summary>
    private void FollowSearch()
    {
        var found = _tiles.Where(tile => _match.Keys.Contains(SettingsKeys.Agent(tile.Key))).ToList();
        if (found.Count == 0 || found.Any(tile => tile.Agent == ShownAgentType &&
                                                  tile.MachineId == ShownSubscriptionsMachine)) return;

        _subsMachine = found[0].MachineId;
        _agentType = found[0].Agent;
    }

    /// <summary>A subscription shows its own name and the plan, or "signed in".</summary>
    private SubscriptionRow Row(AccountRow tile)
    {
        return new SubscriptionRow(
            tile.Key,
            tile.Name,
            tile.PlanName.Length > 0 ? tile.PlanName : T.SignedIn,
            tile.Key == ShownDefaultId,
            tile.Key == _selectedRowKey,
            _match.Keys.Contains(SettingsKeys.Agent(tile.Key)),
            tile.Key == _renamingKey,
            tile.Key == _renamingKey ? _renameEditor : null,
            T,
            _choose,
            _selectRow,
            _rename);
    }
}
