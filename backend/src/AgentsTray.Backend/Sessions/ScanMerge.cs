using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Backend.Sessions;

/// <summary>
///     This computer's scan with the servers' parts in it (docs/protocol/README.md, Machines): every server's sessions
///     after this computer's, the usage of every subscription by its key, the recent sessions of all of them newest first
///     (as many as the query asked for), and each server's own part; this computer's error, plan, folders and agents stay
///     as they were.
/// </summary>
public static class ScanMerge
{
    public static SessionsSnapshot Merge(SessionsSnapshot local, IEnumerable<ServerScanPart> parts, SessionsQuery query)
    {
        var servers = parts.ToList();
        if (servers.Count == 0) return local;

        var usage = new Dictionary<string, AccountUsage>(local.Usage, StringComparer.Ordinal);
        foreach (var (key, entry) in servers.SelectMany(part => part.Usage)) usage[key] = entry;

        return local with
        {
            Sessions = [.. local.Sessions, .. servers.SelectMany(part => part.Sessions)],
            Usage = usage,
            Recent = local.Detailed
                ? Newest([.. local.Recent, .. servers.SelectMany(part => part.Recent)], query.RecentSessions)
                : local.Recent,
            Servers = servers.Select(part => part.Server).ToList()
        };
    }

    /// <summary>This computer's history with the servers' after it, newest first.</summary>
    public static IReadOnlyList<RecentSession> MergeHistory(IReadOnlyList<RecentSession> local,
        IEnumerable<IReadOnlyList<RecentSession>> servers)
    {
        var all = servers.ToList();
        return all.Count == 0 ? local : [.. local.Concat(all.SelectMany(list => list)).OrderByDescending(s => s.LastActivity)];
    }

    private static IReadOnlyList<RecentSession> Newest(IReadOnlyList<RecentSession> sessions, int count)
    {
        return sessions.OrderByDescending(session => session.LastActivity).Take(Math.Max(count, 0)).ToList();
    }
}
