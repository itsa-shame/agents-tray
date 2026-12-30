namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>
///     A menu as data. The tray icon's menu is rendered natively (Win32 popup menu, NSMenu, DBusMenu); the card's menus
///     ("+", the folder arrow, the view button, a tile's, a history tab's) by the app itself (<c>MenuLayer</c>).
/// </summary>
public abstract record MenuEntry;