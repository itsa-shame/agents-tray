namespace AgentsTray.UI.Platform;

/// <summary>
///     A menu as data. The tray icon's menu is rendered natively (Win32 popup menu, NSMenu, DBusMenu); the card's menus
///     ("+", the folder arrow, the view button, a tile's, a history tab's) by the app itself (<c>MenuLayer</c>).
/// </summary>
public abstract record MenuEntry;

/// <param name="IsDefault">Shown in bold where the platform can (the default action).</param>
/// <param name="IsEnabled">False shows the entry greyed out; it cannot be chosen.</param>
public sealed record MenuCommand(
    string Text,
    Action Run,
    bool IsDefault = false,
    bool IsChecked = false,
    bool IsEnabled = true) : MenuEntry;

public sealed record MenuSeparator : MenuEntry;

public sealed record SubMenu(string Text, IReadOnlyList<MenuEntry> Items) : MenuEntry;