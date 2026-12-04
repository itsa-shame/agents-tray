namespace AgentsTray.App.Linux.Tray.Menu;

/// <summary>
///     One state of a menu as a panel sees it (dbusmenu on Linux): the items with their stable ids, every item by its id,
///     the shape (the ids in order with their children) and the revision, which goes up whenever the shape changes. Id 0
///     is the root, which is no item of its own. Made by <see cref="StableMenuIds{T}" />.
/// </summary>
internal sealed record MenuLayout<T>(
    uint Revision,
    string Shape,
    IReadOnlyList<MenuLayoutNode<T>> Items,
    IReadOnlyDictionary<int, MenuLayoutNode<T>> ById)
{
    /// <summary>Before the first menu: revision 1, no items.</summary>
    public static MenuLayout<T> Empty { get; } = new(1, "", [], new Dictionary<int, MenuLayoutNode<T>>());

    /// <summary>The item with <paramref name="id" />; null for the root (0) and for an id this layout does not have.</summary>
    public MenuLayoutNode<T>? Find(int id)
    {
        return ById.GetValueOrDefault(id);
    }
}