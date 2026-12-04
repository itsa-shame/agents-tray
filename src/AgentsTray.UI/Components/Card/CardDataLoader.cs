using AgentsTray.Core.Services.Sessions;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.UI.Components.Card.Models;

namespace AgentsTray.UI.Components.Card;

/// <summary>The card's data from this machine: the sessions service's scan, and the history service's finished sessions.</summary>
public sealed class CardDataLoader(ISessionsService sessions, IHistoryService history) : ICardDataSource
{
    public const int RecentSessionCount = 5;
    public const int RecentFolderCount = 8;

    /// <summary>The most sessions per agent the search reads.</summary>
    public const int HistoryCount = 500;

    public CardSnapshot Load(bool detailed)
    {
        var scan = sessions.Scan();
        if (!detailed) return Snapshot(scan, [], [], false);

        var recent = history.Recent(scan, RecentSessionCount);
        return Snapshot(scan, recent, history.RecentFolders(scan, recent, RecentFolderCount), true);
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds)
    {
        return history.History(excludeIds, HistoryCount);
    }

    public void Housekeeping()
    {
        sessions.Housekeeping();
    }

    private static CardSnapshot Snapshot(SessionsSnapshot scan, IReadOnlyList<RecentSession> recent,
        IReadOnlyList<string> folders, bool detailed)
    {
        return new CardSnapshot(scan.Scan, scan.Usage, scan.MainPlan, recent, folders, detailed, scan.Now)
            { Agents = scan.Installed, SignedIn = scan.SignedIn };
    }
}