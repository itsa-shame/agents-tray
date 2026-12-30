namespace AgentsToolkit.UI.Common.Platform;

public sealed record SubMenu(string Text, IReadOnlyList<MenuEntry> Items) : MenuEntry;