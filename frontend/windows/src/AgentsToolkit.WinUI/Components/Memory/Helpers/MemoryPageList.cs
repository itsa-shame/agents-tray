using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Components.Memory.Models;

namespace AgentsToolkit.WinUI.Components.Memory.Helpers;

/// <summary>The memory browser's list: the pages narrowed by the filter and put in the chosen order.</summary>
public static class MemoryPageList
{
    /// <param name="writerName">Who wrote it, in words: what the filter and the order by writer go by.</param>
    public static IReadOnlyList<MemoryPageInfo> View(IEnumerable<MemoryPageInfo> pages, MemoryFilter filter,
        MemorySort sort, bool descending, Func<MemoryWriter, string> writerName)
    {
        var kept = pages.Where(page => (filter.Upkeep || !IsUpkeep(page)) &&
            (filter.Project.Length == 0 || page.Project == filter.Project) &&
            (filter.Kind.Length == 0 || page.Kind == filter.Kind) &&
            (filter.Writer.Length == 0 || writerName(page.AddedBy) == filter.Writer ||
             writerName(page.ChangedBy) == filter.Writer));
        var ordered = sort switch
        {
            MemorySort.Changed => By(kept, page => page.Changed, Comparer<DateTimeOffset>.Default, descending),
            MemorySort.Added => By(kept, page => page.Added, Comparer<DateTimeOffset>.Default, descending),
            MemorySort.Title => By(kept, page => page.Title, StringComparer.CurrentCultureIgnoreCase, descending),
            MemorySort.Project => By(kept, page => page.Project, StringComparer.CurrentCultureIgnoreCase, descending),
            _ => By(kept, page => writerName(page.ChangedBy), StringComparer.CurrentCultureIgnoreCase, descending)
        };
        // Equal ones: the last changed first, then a fixed order, so the list never shuffles.
        return ordered.ThenByDescending(page => page.Changed).ThenBy(page => page.Project, StringComparer.Ordinal)
            .ThenBy(page => page.Path, StringComparer.Ordinal).ToList();
    }

    /// <summary>A page the store writes for itself: its daily report on a project.</summary>
    public static bool IsUpkeep(MemoryPageInfo page)
    {
        return page.ChangedBy.Kind == MemoryWriterKind.Store;
    }

    /// <summary>Whether an order starts with the largest: the newest first for a time, A to Z for a name.</summary>
    public static bool StartsDescending(MemorySort sort)
    {
        return sort is MemorySort.Changed or MemorySort.Added;
    }

    private static IOrderedEnumerable<MemoryPageInfo> By<TKey>(IEnumerable<MemoryPageInfo> pages,
        Func<MemoryPageInfo, TKey> key, IComparer<TKey> comparer, bool descending)
    {
        return descending ? pages.OrderByDescending(key, comparer) : pages.OrderBy(key, comparer);
    }
}
