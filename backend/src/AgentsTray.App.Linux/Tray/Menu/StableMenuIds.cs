using System.Globalization;

namespace AgentsTray.App.Linux.Tray.Menu;

/// <summary>
///     Gives a menu's items ids so that an id stands for one item with one set of properties, never another: an item keeps
///     the id of its path (the keys from the root down to it, a repeat among its siblings counted), a new path gets a new
///     id, and no id is given out twice. GNOME's AppIndicator extension merges an updated layout into the items it has by
///     id
///     and keeps properties the new item no longer has: with ids numbered afresh on every rebuild, a separator turned into
///     "Language ›" and "Add subscription…" took the language's check mark. The key of an item is everything its
///     properties
///     come from. Not thread-safe: one caller at a time.
/// </summary>
internal sealed class StableMenuIds<T>(Func<T, string> keyOf, Func<T, IReadOnlyList<T>> childrenOf)
{
    // Control characters no menu text holds, so a key with "/" or "#1" in it never meets another item's path.
    private const char LevelMark = '\u001F';
    private const char RepeatMark = '\u001E';
    private const int FirstId = 1;

    private readonly Dictionary<string, int> _idsByPath = [];
    private int _nextId = FirstId;

    /// <summary>
    ///     The layout of <paramref name="items" /> after <paramref name="previous" />: its revision goes up only when the
    ///     shape changed.
    /// </summary>
    public MenuLayout<T> Next(MenuLayout<T> previous, IReadOnlyList<T> items)
    {
        var nodes = Number(items, "");
        var shape = Shape(nodes);
        var revision = shape == previous.Shape ? previous.Revision : previous.Revision + 1;
        return new MenuLayout<T>(revision, shape, nodes, nodes.SelectMany(Descendants).ToDictionary(node => node.Id));
    }

    private List<MenuLayoutNode<T>> Number(IReadOnlyList<T> items, string parentPath)
    {
        var repeats = new Dictionary<string, int>();
        var nodes = new List<MenuLayoutNode<T>>(items.Count);
        foreach (var item in items)
        {
            var path = parentPath + LevelMark + keyOf(item);
            var repeat = repeats.GetValueOrDefault(path);
            repeats[path] = repeat + 1;
            if (repeat > 0) path += RepeatMark + repeat.ToString(CultureInfo.InvariantCulture);

            nodes.Add(new MenuLayoutNode<T>(IdOf(path), item, Number(childrenOf(item), path)));
        }

        return nodes;
    }

    private int IdOf(string path)
    {
        if (!_idsByPath.TryGetValue(path, out var id))
        {
            id = _nextId++;
            _idsByPath[path] = id;
        }

        return id;
    }

    private static IEnumerable<MenuLayoutNode<T>> Descendants(MenuLayoutNode<T> node)
    {
        return node.Children.SelectMany(Descendants).Prepend(node);
    }

    /// <summary>The ids in order with their children: equal shapes need no new revision.</summary>
    private static string Shape(IReadOnlyList<MenuLayoutNode<T>> nodes)
    {
        return string.Join(",", nodes.Select(node =>
        {
            var id = node.Id.ToString(CultureInfo.InvariantCulture);
            return node.Children.Count == 0 ? id : $"{id}({Shape(node.Children)})";
        }));
    }
}