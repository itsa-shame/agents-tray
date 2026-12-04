using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Components.Card.Models;

namespace AgentsTray.UI.Components.Card.Helpers;

/// <summary>
///     Recent with pinned sessions: the pins first, in pin order (the fresh data of a pin that is among the newest
///     sessions, else what the pin remembers; a pin that runs now is left out while it runs), then the newest other
///     sessions in the places left, so pins do not make the list longer unless there are more of them than places.
/// </summary>
public static class RecentList
{
    public static IReadOnlyList<RecentEntry> Compose(IReadOnlyList<RecentSession> recent, PinnedSessions pins,
        IReadOnlySet<string> runningIds, int count)
    {
        var pinned = pins.Items
            .Where(pin => !runningIds.Contains(pin.Id))
            .Select(pin =>
                new RecentEntry(recent.FirstOrDefault(session => session.SessionId == pin.Id) ?? RecentSession.From(pin), true))
            .ToList();
        var others = recent
            .Where(session => !pins.Contains(session.SessionId))
            .Take(Math.Max(0, count - pinned.Count))
            .Select(session => new RecentEntry(session, false));
        return [.. pinned, .. others];
    }
}