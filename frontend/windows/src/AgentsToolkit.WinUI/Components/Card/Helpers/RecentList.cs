using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Models;

namespace AgentsToolkit.WinUI.Components.Card.Helpers;

/// <summary>
///     Recent with pinned sessions: the pins first, in pin order (the fresh data of a pin that is among the newest
///     sessions, else what the pin remembers; a pin that runs now is left out while it runs), then the newest other
///     sessions in the places left, so pins do not make the list longer unless there are more of them than places. A
///     session is its machine's (a server's session id is matched on that server only).
/// </summary>
public static class RecentList
{
    public static IReadOnlyList<RecentEntry> Compose(IReadOnlyList<RecentSession> recent, PinnedSessions pins,
        IReadOnlySet<string> runningIds, int count)
    {
        var pinned = pins.Items
            .Where(pin => !runningIds.Contains(pin.Id))
            .Select(pin =>
                new RecentEntry(recent.FirstOrDefault(session => pin.Is(session.MachineId, session.SessionId))
                                ?? RecentSession.From(pin), true))
            .ToList();
        var others = recent
            .Where(session => !pins.Contains(session.MachineId, session.SessionId))
            .Take(Math.Max(0, count - pinned.Count))
            .Select(session => new RecentEntry(session, false));
        return [.. pinned, .. others];
    }
}