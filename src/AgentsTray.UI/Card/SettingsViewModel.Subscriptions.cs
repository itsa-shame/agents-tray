using System.Windows.Input;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.UI.Card;

/// <summary>
/// A subscription or login under its agent in the settings' tree: its name and plan, the radio for the
/// default, rename (Claude) and remove (Claude but the main one), or the inline editor while renamed.
/// No live limits, so refreshes do not rebuild it.
/// </summary>
public sealed record SubscriptionItem(
    string Id, string Name, string Detail, bool IsDefault, bool IsMatch, bool CanRename, bool CanRemove, bool IsEditing,
    RenameEditor Editor, Texts T, ICommand Choose, ICommand Rename, ICommand Remove)
{
    public bool IsShown => !IsEditing;
}

/// <summary>
/// An agent in the settings' tree: its mark, name and count, its subscriptions (expanded or not), "+" for
/// Claude (the new subscription's form opens inside the group), "Sign in" while Codex or Antigravity is
/// installed but not signed in.
/// </summary>
public sealed record AgentGroupItem(
    AgentKind Agent, string Name, string CountText, string StatusText, bool IsExpanded, bool HasChildren,
    ValueList<SubscriptionItem> Items, bool CanAdd, bool ShowAddForm, AddSubscriptionEditor? Add, bool ShowSignIn,
    Texts T, ICommand Toggle, ICommand StartAdd, ICommand SignIn)
{
    public bool HasStatus => StatusText.Length > 0;
}

/// <summary>
/// The agents page as a tree: Claude with its subscriptions, Codex and Antigravity with their single
/// login, each installed agent once. The radio marks the default; renaming happens in the row, adding in
/// the Claude group; a search hit opens a collapsed group.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly AgentKind[] GroupOrder = [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity];

    private readonly ICommand _rename;
    private readonly ICommand _remove;
    private readonly ICommand _toggle;
    private readonly ICommand _startAdd;
    private readonly ICommand _signIn;
    private readonly RenameEditor _renameEditor;
    private readonly AddSubscriptionEditor _addEditor;
    private IReadOnlyList<AccountRow> _tiles = [];
    private IReadOnlyList<AgentKind> _installed = [];
    private IReadOnlyList<AgentKind> _signedIn = [];
    private IReadOnlySet<AgentKind> _collapsed = new HashSet<AgentKind>();
    private IReadOnlyList<AgentGroupItem> _groups = [];
    private string? _renamingId;
    private bool _adding;

    public IReadOnlyList<AgentGroupItem> Groups { get => _groups; private set => SetList(ref _groups, value); }

    /// <summary>Esc in the settings: stops a rename or an add in progress first. True when there was one.</summary>
    public bool CancelEditing()
    {
        var editing = _renamingId is not null || _adding;
        CancelRename();
        CancelAdd();
        return editing;
    }

    private void Choose(string id)
    {
        if (Tile(id) is { IsDefault: false } tile)
        {
            _actions.UseAccount(tile);
        }
    }

    private void Toggle(AgentKind agent)
    {
        _collapsed = _collapsed.Contains(agent)
            ? _collapsed.Where(a => a != agent).ToHashSet()
            : new HashSet<AgentKind>(_collapsed) { agent };
        UpdateSubscriptions();
    }

    private void StartRename(string id)
    {
        if (Tile(id) is not { Agent: AgentKind.Claude } tile)
        {
            return;
        }

        CancelAdd();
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

    private async Task RemoveAsync(string id)
    {
        if (Tile(id) is { CanRemove: true } tile)
        {
            await _actions.RemoveAccountAsync(tile);
        }
    }

    private void StartAdd()
    {
        CancelRename();
        _addEditor.Reset();
        _adding = true;
        _collapsed = _collapsed.Where(a => a != AgentKind.Claude).ToHashSet();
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

    private AccountRow? Tile(string id) => _tiles.FirstOrDefault(tile => tile.Id == id);

    private void UpdateSubscriptions()
    {
        if (_renamingId is { } renaming && Tile(renaming) is null)
        {
            // Removed meanwhile.
            _renamingId = null;
        }

        Groups = GroupOrder
            .Where(agent => _installed.Contains(agent) || _tiles.Any(tile => tile.Agent == agent))
            .Select(Group)
            .ToList();
    }

    private AgentGroupItem Group(AgentKind agent)
    {
        var items = _tiles.Where(tile => tile.Agent == agent).Select(Item).ToList();
        var isClaude = agent == AgentKind.Claude;
        var signedIn = isClaude || items.Count > 0 || _signedIn.Contains(agent);
        var showAdd = isClaude && _adding;
        var expanded = !_collapsed.Contains(agent) || items.Any(item => item.IsMatch || item.IsEditing) || showAdd;
        return new AgentGroupItem(
            agent,
            AgentKinds.DisplayName(agent),
            isClaude && items.Count > 0 ? items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) : "",
            signedIn ? "" : T.NotSignedIn,
            expanded,
            HasChildren: items.Count > 0 || showAdd,
            new ValueList<SubscriptionItem>(items),
            CanAdd: isClaude,
            showAdd,
            isClaude ? _addEditor : null,
            ShowSignIn: !signedIn,
            T,
            _toggle,
            _startAdd,
            _signIn);
    }

    /// <summary>A Claude subscription shows its own name and plan; a Codex or Antigravity login its plan (the group names the agent).</summary>
    private SubscriptionItem Item(AccountRow tile)
    {
        var isClaude = tile.Agent == AgentKind.Claude;
        var name = isClaude ? tile.Name : tile.PlanName.Length > 0 ? tile.PlanName : T.SignedIn;
        return new SubscriptionItem(
            tile.Id,
            name,
            isClaude ? tile.PlanName : "",
            tile.IsDefault,
            _match.Keys.Contains(SettingsKeys.Agent(tile.Id)),
            CanRename: isClaude,
            tile.CanRemove,
            IsEditing: tile.Id == _renamingId,
            _renameEditor,
            T,
            _choose,
            _rename,
            _remove);
    }
}
