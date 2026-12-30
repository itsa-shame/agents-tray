using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Entities.Settings;

/// <summary>hotkeys: an action's global shortcut, <c>toggleCard</c> → <c>Ctrl+Alt+K</c>.</summary>
internal sealed class HotkeyEntity
{
    public required string Action { get; set; }

    public required string Hotkey { get; set; }

    /// <summary>The binding; null for an unknown action or a shortcut that does not parse.</summary>
    public HotkeyBinding? ToHotkeyBinding()
    {
        return Hotkeys.ParseAction(Action) is { } action && Domain.Config.Hotkey.Parse(Hotkey) is { } hotkey
            ? new HotkeyBinding(action, hotkey)
            : null;
    }

    public static HotkeyEntity From(HotkeyBinding binding)
    {
        return new HotkeyEntity { Action = Hotkeys.Code(binding.Action), Hotkey = binding.Hotkey.Text };
    }
}
