namespace AgentsTray.Core.Presentation;

/// <summary>An item of a <see cref="MenuLayout{T}" />: its stable id, the item itself and its children.</summary>
public sealed record MenuLayoutNode<T>(int Id, T Item, IReadOnlyList<MenuLayoutNode<T>> Children);