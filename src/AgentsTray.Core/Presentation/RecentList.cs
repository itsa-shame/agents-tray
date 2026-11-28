using AgentsTray.Core.Config;
using AgentsTray.Core.Sessions;

namespace AgentsTray.Core.Presentation;

/// <summary>A line of Recent: the session and whether it is pinned.</summary>
public sealed record RecentEntry(RecentSession Session, bool IsPinned);

/// <summary>
/// Recent with pinned sessions: the pins first, in pin order (the fresh data of a pin that is among the newest
/// sessions, else what the pin remembers; a pin that runs now is left out while it runs), then the newest other
/// sessions in the places left, so pins do not make the list longer unless there are more of them than places.
/// </summary>
public static class RecentList
{
    public static IReadOnlyList<RecentEntry> Compose(IReadOnlyList<RecentSession> recent, PinnedSessions pins, IReadOnlySet<string> runningIds, int count)
    {
        var pinned = pins.Items
            .Where(pin => !runningIds.Contains(pin.Id))
            .Select(pin => new RecentEntry(recent.FirstOrDefault(session => session.SessionId == pin.Id) ?? pin.ToRecent(), true))
            .ToList();
        var others = recent
            .Where(session => !pins.Contains(session.SessionId))
            .Take(Math.Max(0, count - pinned.Count))
            .Select(session => new RecentEntry(session, false));
        return [.. pinned, .. others];
    }
}

/// <summary>The page numbers a pager shows (0-based): the first, the last, the current one and its neighbours, null for a gap.</summary>
public static class Pager
{
    public static IReadOnlyList<int?> Pages(int current, int count)
    {
        if (count <= 1)
        {
            return [0];
        }

        var shown = new SortedSet<int> { 0, count - 1 };
        foreach (var page in new[] { current - 1, current, current + 1 }.Where(page => page >= 0 && page < count))
        {
            shown.Add(page);
        }

        var pages = new List<int?>();
        int? previous = null;
        foreach (var page in shown)
        {
            if (previous is { } last && page - last == 2)
            {
                pages.Add(last + 1);
            }
            else if (previous is { } before && page - before > 2)
            {
                pages.Add(null);
            }

            pages.Add(page);
            previous = page;
        }

        return pages;
    }
}
