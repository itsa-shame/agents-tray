namespace AgentsToolkit.Domain.Config;

/// <summary>One action's global shortcut, as <see cref="Hotkeys" /> holds it and the hotkeys table stores it.</summary>
public sealed record HotkeyBinding(HotkeyAction Action, Hotkey Hotkey);
