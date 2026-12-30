using System.ComponentModel;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Sessions;

/// <summary>The finished sessions, each agent's read by its sessions part; a failure reading one does not hide the others.</summary>
public sealed class HistoryService(ISessionsService sessions, ILogger<HistoryService> logger) : IHistoryService
{
    public IReadOnlyList<RecentSession> Recent(SessionsScan snapshot, int max)
    {
        var active = snapshot.Scan.Sessions.Select(session => session.SessionId).ToHashSet();
        return snapshot.Scans
            .SelectMany(scan =>
                Guard(scan.Agent, "recent", () => sessions.SessionsOf(scan.Agent).Recent(scan, active, max)))
            .OrderByDescending(session => session.LastActivity)
            .Take(max)
            .ToList();
    }

    public IReadOnlyList<string> RecentFolders(SessionsScan snapshot, IReadOnlyList<RecentSession> recent, int max)
    {
        return snapshot.Scans
            .SelectMany(scan =>
                Guard(scan.Agent, "recent folders", () => sessions.SessionsOf(scan.Agent).RecentFolders(max)))
            .Concat(recent.Select(session => session.Cwd).Where(Directory.Exists))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return sessions.AgentsToRead()
            .SelectMany(agent => Guard(agent, "history", () => sessions.SessionsOf(agent).History(excludeIds, max)))
            .OrderByDescending(session => session.LastActivity)
            .ToList();
    }

    private IReadOnlyList<T> Guard<T>(AgentKind agent, string what, Func<IReadOnlyList<T>> read)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException
                                          or Win32Exception)
        {
            logger.LogError(error, "{What} of {Agent} failed", what, AgentKinds.Code(agent));
            return [];
        }
    }
}