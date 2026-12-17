using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.Helpers;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Rows;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page, like an IDE's table settings: a select picks the machine (shown once a server is added: this
///     computer or a server, decision 4: a server has its own subscriptions), a select picks the agent type (the ones
///     installed there), the table lists its subscriptions there. The toolbar adds ("+": the Add subscription window for
///     the agent and the machine shown), removes the selected row, and opens its sheet (✎, or a double click: the name,
///     the browser profile, the shared memory; docs/settings-sheets/PLAN.md). The radio drafts the default (a
///     subscription key: a server's is <c>machine/id</c>); adding, renaming and removing happen at once on the machine
///     shown (they have their own confirmations). A search hit on another type's or machine's row switches the selects.
///     A server that is not connected shows its last subscriptions with a note; a change there is refused by the backend
///     and told.
/// </summary>
public sealed partial class SettingsViewModel
{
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

    public string AddTip => ShownAgentType switch
    {
        AgentKind.Claude => T.AddClaudeSubscription,
        AgentKind.Antigravity => T.AddAntigravitySubscription,
        _ => T.AddCodexSubscription
    };

    public bool CanRemoveRow => SelectedTile is { CanRemove: true };

    /// <summary>A row is selected: its sheet can open.</summary>
    public bool CanEditRow => SelectedTile is not null;

    public ICommand ChooseAgentTypeCommand { get; }
    public ICommand ChooseSubscriptionsMachineCommand { get; }
    public ICommand AddRowCommand { get; }
    public ICommand RemoveRowCommand { get; }
    public ICommand EditRowCommand { get; }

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

    private static readonly AgentKind[] AgentOrder = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    private readonly ICommand _edit;
    private readonly ICommand _selectRow;
    private AgentKind? _agentType;
    private IReadOnlyList<SelectOption> _agentTypes = [];
    private IReadOnlyList<AgentKind> _installed = [];
    private IReadOnlyList<SubscriptionRow> _rows = [];
    private string? _selectedRowKey;
    private IReadOnlyList<AgentKind> _signedIn = [];
    private Domain.Sessions.SessionsSnapshot? _scan;
    private string? _subsMachine;
    private IReadOnlyList<AccountRow> _tiles = [];

    /// <summary>Esc in the settings: closes a sheet or stops a rename on the Machines page first. True when there was one.</summary>
    public bool CancelEditing()
    {
        var editing = HasSheet;
        CloseSheet();
        StopSubscriptionEdits();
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
        CancelSync();
        CancelTransfer();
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

    /// <summary>"+": the Add subscription window, which signs the agent in first where it is not.</summary>
    private void AddRow()
    {
        _actions.OpenAddSubscription(ShownSubscriptionsMachine, ShownAgentType);
    }

    private void RemoveRow()
    {
        if (SelectedTile is { CanRemove: true } tile) _ = _actions.RemoveAccountAsync(tile);
    }

    private void EditRow()
    {
        if (SelectedTile is { } tile) OpenSubscription(tile.Key);
    }

    /// <summary>The subscription's sheet: the row is selected, so the browser profile's options are its own.</summary>
    private void OpenSubscription(string key)
    {
        if (Tile(key) is not { } tile) return;

        CloseSheet();
        StopSubscriptionEdits();
        _selectedRowKey = key;
        UpdateSubscriptions();
        var browsers = _draft.Browsers;
        OpenSheet(new SubscriptionSheetViewModel(tile, T,
            (name, memory) => SaveSubscriptionAsync(tile, name, memory),
            () => RestoreBrowsers(browsers),
            connected => MemoryConnectionHelp(tile, connected)));
    }

    /// <summary>The sheet's Save: the new name, then the memory switch; the first refusal in words.</summary>
    private async Task<string?> SaveSubscriptionAsync(AccountRow tile, string? name, bool? memory)
    {
        if (name is not null && await _actions.RenameAccountAsync(tile.MachineId, tile.Id, name) is { } refused)
            return refused;

        return memory is { } connect ? await _actions.SetSharedMemoryAsync(tile.MachineId, tile.Id, connect) : null;
    }

    /// <summary>Cancel in the sheet: the browser profiles as drafted before it opened.</summary>
    private void RestoreBrowsers(BrowserProfiles? drafted)
    {
        if (_draft.Browsers != drafted) Change(draft => draft with { Browsers = drafted });
    }

    /// <summary>A subscription by its key (its id on this computer, <c>machine/id</c> on a server).</summary>
    private AccountRow? Tile(string key)
    {
        return _tiles.FirstOrDefault(tile => tile.Key == key);
    }

    private void UpdateSubscriptions()
    {
        if (_syncKey is { } syncing && Tile(syncing) is null) CloseSheet();
        if (_transferKey is { } copying &&
            (Tile(copying) is null || (_transferTarget is { } into && Tile(into) is null)))
            // The source or the target was removed meanwhile.
            CloseSheet();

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
        Raise(nameof(AddTip));
        Raise(nameof(CanRemoveRow));
        Raise(nameof(CanEditRow));
        RaiseMaster();
        RaiseTransfer();
        UpdateBrowser();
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
            tile.IsMaster,
            tile.Key == ShownDefaultId,
            tile.Key == _selectedRowKey,
            _match.Keys.Contains(SettingsKeys.Agent(tile.Key)),
            T,
            _choose,
            _selectRow,
            _edit);
    }
}
