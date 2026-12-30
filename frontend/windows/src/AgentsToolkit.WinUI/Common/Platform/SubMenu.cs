namespace AgentsToolkit.WinUI.Common.Platform;

public sealed record SubMenu(string Text, IReadOnlyList<MenuEntry> Items) : MenuEntry;