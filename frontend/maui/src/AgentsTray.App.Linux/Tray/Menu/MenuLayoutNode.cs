namespace AgentsTray.App.Linux.Tray.Menu;

/// <summary>An item of a <see cref="MenuLayout{T}" />: its stable id, the item itself and its children.</summary>
internal sealed record MenuLayoutNode<T>(int Id, T Item, IReadOnlyList<MenuLayoutNode<T>> Children);