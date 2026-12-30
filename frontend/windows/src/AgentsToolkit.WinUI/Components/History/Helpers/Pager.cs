namespace AgentsToolkit.WinUI.Components.History.Helpers;

/// <summary>
///     The page numbers a pager shows (0-based): the first, the last, the current one and its neighbours, null for a
///     gap.
/// </summary>
public static class Pager
{
    public static IReadOnlyList<int?> Pages(int current, int count)
    {
        if (count <= 1) return [0];

        var shown = new SortedSet<int> { 0, count - 1 };
        foreach (var page in new[] { current - 1, current, current + 1 }.Where(page => page >= 0 && page < count))
            shown.Add(page);

        var pages = new List<int?>();
        int? previous = null;
        foreach (var page in shown)
        {
            if (previous is { } last && page - last == 2)
                pages.Add(last + 1);
            else if (previous is { } before && page - before > 2) pages.Add(null);

            pages.Add(page);
            previous = page;
        }

        return pages;
    }
}