using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Core.Services.Sessions;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.MachineHost.Sessions;

/// <summary>This machine's sessions: one scan of every agent read, with the recent sessions and folders when asked.</summary>
public sealed class LiveSessionSource(ISessionsService sessions, IHistoryService history)
    : ISessionSource
{
    public SessionsSnapshot Scan(SessionsQuery query)
    {
        var scan = sessions.Scan();
        if (!query.Detailed) return Snapshot(scan, [], [], false);

        var recent = history.Recent(scan, query.RecentSessions);
        return Snapshot(scan, recent, history.RecentFolders(scan, recent, query.RecentFolders), true);
    }

    public IReadOnlyList<RecentSession> History(IReadOnlyCollection<string> excludeIds, int max)
    {
        return history.History(excludeIds.ToHashSet(StringComparer.Ordinal), max);
    }

    /// <summary>The folders of Claude's prompt histories (every Claude folder's).</summary>
    public IReadOnlyList<string> RecentFolders(int max)
    {
        return sessions.SessionsOf(AgentKind.Claude).RecentFolders(max);
    }

    public void Housekeeping()
    {
        sessions.Housekeeping();
    }

    private static SessionsSnapshot Snapshot(SessionsScan scan, IReadOnlyList<RecentSession> recent,
        IReadOnlyList<string> folders, bool detailed)
    {
        return new SessionsSnapshot(scan.Scan.Sessions, scan.Scan.Error, scan.Usage, scan.MainPlan, recent, folders,
            detailed, scan.Now) { Installed = scan.Installed, SignedIn = scan.SignedIn, Plans = scan.Plans };
    }
}
