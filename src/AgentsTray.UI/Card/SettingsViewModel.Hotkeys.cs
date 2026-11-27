using System.Windows.Input;
using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;

namespace AgentsTray.UI.Card;

/// <summary>
/// A row of the keymap tree: a folder (chevron, folder icon, name) or an action (its name, its keys as a key
/// cap, "Not set", or "Press keys…" while recording, and a problem under it when there is one).
/// </summary>
public sealed record ShortcutRow(
    ShortcutGroup Group, HotkeyAction? Action, string Title, string Keys, bool IsSet, bool IsRecording, string? Problem,
    bool IsMatch, bool IsSelected, bool IsExpanded, ICommand Toggle, ICommand Select, ICommand Record)
{
    public bool IsGroup => Action is null;
    public bool IsAction => Action is not null;
    public bool HasProblem => Problem is not null;
    public bool ShowKeys => IsAction && (IsSet || IsRecording);
    public bool ShowNotSet => IsAction && !IsSet && !IsRecording;
}

/// <summary>
/// The keyboard shortcuts page as an IDE's keymap: a toolbar (expand all, collapse all, record the selected
/// action's shortcut, remove it; a filter and "find by shortcut" on the right), the actions in folders. A
/// click selects an action, a double click or ✎ records its next key combination (the shell keeps it from
/// other apps meanwhile) into the draft; a chord without Ctrl, Alt or Win, or one another action has, is
/// refused with a reason; a saved one another app holds is marked (known after Apply registers it).
/// </summary>
public sealed partial class SettingsViewModel
{
    private readonly ICommand _record;
    private readonly ICommand _toggleShortcutGroup;
    private readonly ICommand _selectShortcut;
    private IReadOnlyList<HotkeyAction> _taken = [];
    private IReadOnlyDictionary<HotkeyAction, string> _problems = new Dictionary<HotkeyAction, string>();
    private HotkeyAction? _recording;
    private HotkeyAction? _selectedShortcut;
    private bool _findingShortcut;
    private Hotkey? _foundShortcut;
    private string _shortcutFilter = "";
    private IReadOnlySet<ShortcutGroup> _closedShortcutGroups = new HashSet<ShortcutGroup>();
    private IReadOnlyList<ShortcutRow> _shortcutRows = [];

    public IReadOnlyList<ShortcutRow> ShortcutRows { get => _shortcutRows; private set => SetList(ref _shortcutRows, value); }

    public bool HasNoShortcutRows => ShortcutRows.Count == 0;

    /// <summary>The filter above the tree: typing drops a shortcut found by its keys.</summary>
    public string ShortcutFilter
    {
        get => _shortcutFilter;
        set
        {
            if (Set(ref _shortcutFilter, value ?? ""))
            {
                _foundShortcut = null;
                UpdateHotkeys();
            }
        }
    }

    /// <summary>"Find by shortcut" is waiting for keys (its button is accent meanwhile).</summary>
    public bool IsFindingShortcut => _findingShortcut;

    public bool CanEditShortcut => _selectedShortcut is not null;

    public bool CanRemoveShortcut => _selectedShortcut is { } action && ShownHotkeys.For(action) is not null;

    public ICommand ExpandAllShortcutsCommand { get; }
    public ICommand CollapseAllShortcutsCommand { get; }
    public ICommand EditShortcutCommand { get; }
    public ICommand RemoveShortcutCommand { get; }
    public ICommand FindShortcutCommand { get; }

    /// <summary>The actions whose shortcut another app holds (the last registration's answer).</summary>
    public void SetTaken(IReadOnlyList<HotkeyAction> taken)
    {
        _taken = taken;
        UpdateHotkeys();
    }

    /// <summary>A recording (an action's or "find by shortcut") in progress stops.</summary>
    private void StopRecording()
    {
        if (_recording is not null || _findingShortcut)
        {
            _actions.CancelHotkeyRecording();
            _recording = null;
            _findingShortcut = false;
        }
    }

    /// <summary>Records the action's shortcut into the draft; recording the action being recorded again cancels it.</summary>
    private async Task RecordAsync(HotkeyAction action)
    {
        var again = _recording == action;
        StopRecording();
        if (again)
        {
            UpdateHotkeys();
            return;
        }

        _recording = action;
        _selectedShortcut = action;
        _problems = Without(action);
        UpdateHotkeys();
        var chord = await _actions.RecordHotkeyAsync();
        if (_recording != action)
        {
            return;
        }

        _recording = null;
        if (chord is not null)
        {
            var shown = ShownHotkeys;
            var check = shown.Check(action, chord);
            if (check.Problem == HotkeyProblem.None)
            {
                Change(draft => draft with { Hotkeys = shown.With(action, check.Hotkey) });
            }
            else
            {
                _problems = With(action, check.Problem == HotkeyProblem.UsedElsewhere && check.Other is { } other
                    ? string.Format(T.HotkeyUsedFor, T.HotkeyActionName(other))
                    : T.HotkeyNeedsModifier);
            }
        }

        UpdateHotkeys();
    }

    /// <summary>"Find by shortcut": the next key combination filters the tree to the actions that have exactly it.</summary>
    private async Task FindShortcutAsync()
    {
        var again = _findingShortcut;
        StopRecording();
        if (again)
        {
            UpdateHotkeys();
            return;
        }

        _findingShortcut = true;
        UpdateHotkeys();
        var chord = await _actions.RecordHotkeyAsync();
        if (!_findingShortcut)
        {
            return;
        }

        _findingShortcut = false;
        if (chord is not null && Hotkey.FromChord(chord) is { } shortcut)
        {
            // Shown in the filter box without counting as typing, which would drop it again.
            _shortcutFilter = shortcut.Text;
            _foundShortcut = shortcut;
            Raise(nameof(ShortcutFilter));
        }

        UpdateHotkeys();
    }

    private void RemoveShortcut()
    {
        if (_selectedShortcut is not { } action)
        {
            return;
        }

        StopRecording();
        _problems = Without(action);
        var shown = ShownHotkeys;
        Change(draft => draft with { Hotkeys = shown.With(action, null) });
    }

    private void ToggleShortcutGroup(ShortcutGroup group)
    {
        _closedShortcutGroups = _closedShortcutGroups.Contains(group)
            ? _closedShortcutGroups.Where(closed => closed != group).ToHashSet()
            : new HashSet<ShortcutGroup>(_closedShortcutGroups) { group };
        UpdateHotkeys();
    }

    private void SetAllShortcutGroups(bool open)
    {
        _closedShortcutGroups = open ? new HashSet<ShortcutGroup>() : ShortcutTree.Groups.ToHashSet();
        UpdateHotkeys();
    }

    private void SelectShortcut(HotkeyAction action)
    {
        _selectedShortcut = action;
        UpdateHotkeys();
    }

    /// <summary>Rebuilds the tree: the folders with an action the filter keeps (all open while filtering), then their actions.</summary>
    private void UpdateHotkeys()
    {
        var hotkeys = ShownHotkeys;
        var saved = _config?.Hotkeys ?? Core.Config.Hotkeys.None;
        var kept = (_foundShortcut is { } found ? ShortcutTree.FilterByShortcut(hotkeys, found) : ShortcutTree.Filter(hotkeys, ShortcutFilter)).ToHashSet();
        var filtering = _foundShortcut is not null || ShortcutFilter.Trim().Length > 0;
        var rows = new List<ShortcutRow>();
        foreach (var group in ShortcutTree.Groups)
        {
            var actions = ShortcutTree.ActionsOf(group).Where(kept.Contains).ToList();
            if (actions.Count == 0)
            {
                continue;
            }

            var open = filtering || !_closedShortcutGroups.Contains(group);
            rows.Add(new ShortcutRow(group, null, ShortcutTree.GroupName(T, group), "", false, false, null, false, false, open,
                _toggleShortcutGroup, _selectShortcut, _record));
            if (open)
            {
                rows.AddRange(actions.Select(action => ActionRow(group, action, hotkeys, saved)));
            }
        }

        // The toolbar acts on the selected action only while it can be seen.
        if (_selectedShortcut is { } selected && !rows.Any(row => row.Action == selected))
        {
            _selectedShortcut = null;
        }

        ShortcutRows = rows;
        Raise(nameof(HasNoShortcutRows));
        Raise(nameof(IsFindingShortcut));
        Raise(nameof(CanEditShortcut));
        Raise(nameof(CanRemoveShortcut));
    }

    private ShortcutRow ActionRow(ShortcutGroup group, HotkeyAction action, Hotkeys hotkeys, Hotkeys saved)
    {
        var hotkey = hotkeys.For(action);
        var recording = _recording == action;
        // "Taken" is the registration's answer for the saved shortcut; a drafted one is not registered yet.
        var taken = hotkey is not null && hotkey == saved.For(action) && _taken.Contains(action);
        var problem = _problems.GetValueOrDefault(action) ?? (taken ? T.HotkeyTaken : null);
        var isMatch = _match.Keys.Contains(SettingsKeys.Shortcut(action)) || ShortcutTree.NameMatches(action, ShortcutFilter);
        return new ShortcutRow(group, action, T.HotkeyActionName(action), recording ? T.HotkeyRecording : hotkey?.Text ?? T.HotkeyNotSet,
            hotkey is not null, recording, problem, isMatch, _selectedShortcut == action, true, _toggleShortcutGroup, _selectShortcut, _record);
    }

    private Dictionary<HotkeyAction, string> With(HotkeyAction action, string problem) =>
        new(_problems) { [action] = problem };

    private Dictionary<HotkeyAction, string> Without(HotkeyAction action) =>
        _problems.Where(pair => pair.Key != action).ToDictionary(pair => pair.Key, pair => pair.Value);
}
