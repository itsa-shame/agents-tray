using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Presentation;

/// <summary>How the subscriptions are drawn above the selected one's details; the block keeps one size in every view.</summary>
public enum TileMode
{
    /// <summary>Tiles: limit rings around the agent's mark, the name under them, in one row.</summary>
    Row,

    /// <summary>Icons: smaller rings and the mark, no name (the details and the tooltip name it), in two rows.</summary>
    TwoRows,

    /// <summary>A search box over a scrolling list: mark, name, plan and the two rings' percentages per line.</summary>
    List
}

/// <summary>
///     The subscriptions' layout in the chosen view (config <c>subscriptionView</c>), or by their number until one is
///     chosen: up to <see cref="RowMax" /> tiles, up to <see cref="TwoRowsMax" /> icons, more the list. Tiles past
///     <see cref="RowMax" /> turn pages of <see cref="RowMax" />; icons past <see cref="TwoRowsMax" /> scroll sideways.
/// </summary>
/// <param name="Rows">How many tiles or icons each row holds, top to bottom; empty for the list.</param>
public sealed record TileLayout(TileMode Mode, IReadOnlyList<int> Rows)
{
    /// <summary>Tiles of 76 with gaps of 2 in the card's 316 wide tile area (380 less padding and the "+" column).</summary>
    public const int RowMax = 4;

    /// <summary>Icons of 37 with gaps of 2 in the same area.</summary>
    public const int IconsPerRow = 8;

    public const int TwoRowsMax = 2 * IconsPerRow;

    /// <summary>The icons are wider than the tile area, so they scroll sideways under a scroll bar (tiles turn pages instead).</summary>
    public bool Scrolls => Mode == TileMode.TwoRows && Rows.Sum() > TwoRowsMax;

    /// <summary>Tiles: pages of <see cref="RowMax" />; icons and the list: one page.</summary>
    public int PageCount => Mode == TileMode.Row && Rows.Sum() > RowMax ? (Rows.Sum() + RowMax - 1) / RowMax : 1;

    // Records compare lists by reference; layouts with the same rows are equal.
    public bool Equals(TileLayout? other)
    {
        return other is not null && Mode == other.Mode && Rows.SequenceEqual(other.Rows);
    }

    /// <summary>The view while none is chosen: the one the number of subscriptions fits without scrolling.</summary>
    public static TileMode DefaultView(int count)
    {
        return count switch
        {
            <= RowMax => TileMode.Row,
            <= TwoRowsMax => TileMode.TwoRows,
            _ => TileMode.List
        };
    }

    public static TileLayout For(int count, TileMode view)
    {
        return view switch
        {
            _ when count <= 0 => new TileLayout(view, []),
            TileMode.Row => new TileLayout(TileMode.Row, [count]),
            TileMode.TwoRows => new TileLayout(TileMode.TwoRows,
                new[] { (count + 1) / 2, count / 2 }.Where(length => length > 0).ToList()),
            _ => new TileLayout(TileMode.List, [])
        };
    }

    /// <summary>
    ///     The view to switch to once, when the number just grew past a limit of the current one: tiles past
    ///     <see cref="RowMax" /> become icons, tiles or icons past <see cref="TwoRowsMax" /> the list. Null otherwise, so a
    ///     view
    ///     chosen afterwards stays until a limit is crossed again.
    /// </summary>
    public static TileMode? AutoSwitch(int previous, int count, TileMode view)
    {
        return view switch
        {
            TileMode.List => null,
            _ when previous <= TwoRowsMax && count > TwoRowsMax => TileMode.List,
            TileMode.Row when previous <= RowMax && count > RowMax => TileMode.TwoRows,
            _ => null
        };
    }

    /// <summary>The page the item at <paramref name="index" /> is on.</summary>
    public int PageOf(int index)
    {
        return Mode == TileMode.Row ? ClampPage(index / RowMax) : 0;
    }

    public int ClampPage(int page)
    {
        return Math.Clamp(page, 0, PageCount - 1);
    }

    /// <summary>
    ///     The rows <paramref name="page" /> shows: tiles a row of that page's items, icons all their rows, the list
    ///     none.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<T>> PageRows<T>(IReadOnlyList<T> items, int page)
    {
        return Mode switch
        {
            TileMode.Row when Rows.Count > 0 => [items.Skip(ClampPage(page) * RowMax).Take(RowMax).ToList()],
            TileMode.TwoRows => Split(items),
            _ => []
        };
    }

    /// <summary>The items cut into the rows, in order.</summary>
    public IReadOnlyList<IReadOnlyList<T>> Split<T>(IReadOnlyList<T> items)
    {
        var result = new List<IReadOnlyList<T>>();
        var start = 0;
        foreach (var length in Rows)
        {
            result.Add(items.Skip(start).Take(length).ToList());
            start += length;
        }

        return result;
    }

    /// <summary>The list's search: every word of the query in the subscription's name, agent or plan, case aside.</summary>
    public static bool Matches(AccountRow row, string query)
    {
        var text = string.Join(' ', row.Name, AgentKinds.DisplayName(row.Agent), row.PlanName);
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Mode, Rows.Count);
    }
}