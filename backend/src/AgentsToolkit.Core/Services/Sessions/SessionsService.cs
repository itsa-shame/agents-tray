using System.ComponentModel;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Sessions;

/// <summary>The sessions of this machine's agents, each read by the part its agent made over the app's sources.</summary>
public sealed class SessionsService : ISessionsService
{
    private static readonly TimeSpan StatusRetention = TimeSpan.FromDays(14);
    private static readonly TimeSpan InstalledCheckInterval = TimeSpan.FromMinutes(1);
    private readonly IAgentsService _agents;
    private readonly Func<DateTimeOffset> _clock;
    private readonly Func<AgentKind, bool> _isInstalled;
    private readonly ILogger<SessionsService> _logger;
    private readonly IReadOnlyDictionary<AgentKind, IAgentSessions> _parts;
    private IReadOnlyList<AgentKind> _installed = [AgentKind.Claude];
    private DateTimeOffset _installedCheckedAt = DateTimeOffset.MinValue;

    /// <param name="isInstalled">Whether an agent counts as installed: its executable found, or an install scan found it.</param>
    public SessionsService(IAgentsService agents, SessionSources sources, Func<AgentKind, bool> isInstalled,
        ILogger<SessionsService> logger, Func<DateTimeOffset>? clock = null)
    {
        _agents = agents;
        _isInstalled = isInstalled;
        _logger = logger;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _parts = agents.All.ToDictionary(agent => agent.Kind, agent => agent.CreateSessions(sources));
    }

    public SessionsScan Scan()
    {
        var now = _clock();
        var installed = Installed(now);
        var scans = AgentsToRead(installed)
            .Select(agent => Guard(agent, "scan", () => _parts[agent].Scan(now)))
            .OfType<AgentScan>()
            .ToList();
        var usage = new Dictionary<string, AccountUsage>();
        foreach (var (accountId, limit) in scans.SelectMany(scan => scan.Usage)) usage[accountId] = limit;

        var sessions = scans.SelectMany(scan => scan.Sessions)
            .OrderByDescending(session => session.StartedAt)
            .ThenBy(session => session.Pid)
            .ToList();
        var error = scans.Select(scan => scan.Error).FirstOrDefault(text => text is not null);
        if (error is not null) _logger.LogError("scan: {Error}", error);

        var signedIn = installed
            .Where(agent => usage.ContainsKey(AgentKinds.LoginId(agent)) || _agents.Find(agent).IsSignedIn())
            .ToList();
        return new SessionsScan(
            new ScanResult(sessions, scans.SelectMany(scan => scan.StatusRecords).ToList(), error),
            usage, scans.Select(scan => scan.MainPlan).FirstOrDefault(plan => plan is not null), installed, signedIn,
            scans, now)
        {
            Plans = scans.SelectMany(scan => scan.Plans).ToDictionary(StringComparer.Ordinal)
        };
    }

    public IReadOnlyList<AgentKind> Installed()
    {
        return Installed(_clock());
    }

    public IReadOnlyList<AgentKind> AgentsToRead()
    {
        return AgentsToRead(Installed());
    }

    public IAgentSessions SessionsOf(AgentKind agent)
    {
        return _parts[agent];
    }

    public void Housekeeping()
    {
        var now = _clock();
        var removed = 0;
        foreach (var (agent, part) in _parts)
            try
            {
                removed += part.Prune(StatusRetention, now);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(error, "housekeeping of {Agent} failed", AgentKinds.Code(agent));
            }

        if (removed > 0) _logger.LogInformation("housekeeping: removed {Count} stale records", removed);
    }

    private IReadOnlyList<AgentKind> Installed(DateTimeOffset now)
    {
        if (now - _installedCheckedAt < InstalledCheckInterval) return _installed;

        _installed = AgentKinds.All.Where(_isInstalled).ToList();
        _installedCheckedAt = now;
        return _installed;
    }

    private List<AgentKind> AgentsToRead(IReadOnlyList<AgentKind> installed)
    {
        return AgentKinds.All.Where(agent => installed.Contains(agent) || _parts[agent].ScannedWhenNotInstalled)
            .ToList();
    }

    /// <summary>A failure reading one agent must not hide the others.</summary>
    private T? Guard<T>(AgentKind agent, string what, Func<T> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException
                                          or Win32Exception)
        {
            _logger.LogError(error, "{What} {Agent} failed", what, AgentKinds.Code(agent));
            return null;
        }
    }
}