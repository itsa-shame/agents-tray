using System.Windows.Input;
using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;

namespace AgentsTray.UI.Card;

/// <summary>
/// The keyboard shortcuts page: a click on a shortcut records the next key combination (the shell keeps it
/// from other apps meanwhile); a chord without Ctrl, Alt or Win, or one another action has, is refused
/// with a reason; one another app holds is marked.
/// </summary>
public sealed partial class SettingsViewModel
{
    private readonly ICommand _record;
    private readonly ICommand _clear;
    private IReadOnlyList<HotkeyAction> _taken = [];
    private IReadOnlyDictionary<HotkeyAction, string> _problems = new Dictionary<HotkeyAction, string>();
    private HotkeyAction? _recording;
    private IReadOnlyList<HotkeyItem> _hotkeys = [];

    public IReadOnlyList<HotkeyItem> Hotkeys { get => _hotkeys; private set => SetList(ref _hotkeys, value); }

    /// <summary>The actions whose shortcut another app holds (the last registration's answer).</summary>
    public void SetTaken(IReadOnlyList<HotkeyAction> taken)
    {
        _taken = taken;
        UpdateHotkeys();
    }

    /// <summary>Records the action's shortcut; a click on the box being recorded cancels it.</summary>
    private async Task RecordAsync(HotkeyAction action)
    {
        if (_recording is { } current)
        {
            _actions.CancelHotkeyRecording();
            if (current == action)
            {
                return;
            }
        }

        _recording = action;
        _problems = Without(action);
        UpdateHotkeys();
        var chord = await _actions.RecordHotkeyAsync();
        if (_recording != action)
        {
            return;
        }

        _recording = null;
        if (chord is not null && _config is not null)
        {
            var check = _config.Hotkeys.Check(action, chord);
            if (check.Problem == HotkeyProblem.None)
            {
                _actions.SetHotkey(action, check.Hotkey);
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

    private void Clear(HotkeyAction action)
    {
        _problems = Without(action);
        _actions.SetHotkey(action, null);
        UpdateHotkeys();
    }

    private void UpdateHotkeys()
    {
        var hotkeys = _config?.Hotkeys ?? Core.Config.Hotkeys.None;
        Hotkeys = Core.Config.Hotkeys.Actions.Select(action =>
        {
            var hotkey = hotkeys.For(action);
            var recording = _recording == action;
            var problem = _problems.GetValueOrDefault(action) ?? (hotkey is not null && _taken.Contains(action) ? T.HotkeyTaken : null);
            var text = recording ? T.HotkeyRecording : hotkey?.Text ?? T.HotkeyNotSet;
            return new HotkeyItem(action, T.HotkeyActionName(action), text, hotkey is not null, recording, problem,
                _match.Keys.Contains(SettingsKeys.Shortcut(action)), T.HotkeyClear, _record, _clear);
        }).ToList();
    }

    private Dictionary<HotkeyAction, string> With(HotkeyAction action, string problem) =>
        new(_problems) { [action] = problem };

    private Dictionary<HotkeyAction, string> Without(HotkeyAction action) =>
        _problems.Where(pair => pair.Key != action).ToDictionary(pair => pair.Key, pair => pair.Value);
}
