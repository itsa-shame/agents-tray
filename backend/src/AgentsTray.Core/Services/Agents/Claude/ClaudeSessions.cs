using AgentsTray.Core.Services.Sessions.Abstractions;
using AgentsTray.Core.Services.Sessions.Claude;
using AgentsTray.Core.Services.Sessions.Helpers;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.Sessions.Usage;
using AgentsTray.Core.Services.StatusLine.Records;
using AgentsTray.Core.Services.Subscriptions.Helpers;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Core.Services.Agents.Claude;

/// <summary>
///     Claude Code's sessions: its session files with their transcripts and the status line's records (limits per
///     subscription), the finished sessions in its projects folder, and the folders of its prompt history.
/// </summary>
public sealed class ClaudeSessions : IAgentSessions
{
    public bool ScannedWhenNotInstalled => true;

    private readonly TranscriptCache _cache;
    private readonly LaunchMarkerStore _markers;
    private readonly ClaudePaths _paths;
    private readonly IProcessProbe _probe;
    private readonly SessionScanner _scanner;
    private readonly StatusStore _status;

    public ClaudeSessions(ClaudePaths paths, SessionSources sources)
    {
        _paths = paths;
        _cache = sources.Cache;
        _probe = sources.Probe;
        _status = new StatusStore(sources.App.StatusDir);
        _markers = new LaunchMarkerStore(sources.App.LaunchDir);
        _scanner = new SessionScanner(paths, _status, _markers, sources.Probe, sources.Cache);
    }

    public AgentScan Scan(DateTimeOffset now)
    {
        var scan = _scanner.Scan();
        return new AgentScan(AgentKind.Claude, scan.Sessions, UsageAggregator.Latest(scan.StatusRecords, now))
        {
            StatusRecords = scan.StatusRecords,
            Error = scan.Error,
            MainPlan = PlanLabel.FromCredentialsFile(_paths.CredentialsFile)
        };
    }

    public IReadOnlyList<RecentSession> Recent(AgentScan scan, IReadOnlySet<string> excludeIds, int max)
    {
        return History(excludeIds, max);
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return RecentSessionFinder.Find(_paths.ProjectsDir, excludeIds, max, _cache);
    }

    public IReadOnlyList<string> RecentFolders(int max)
    {
        return Sessions.Helpers.RecentFolders.Read(_paths.HistoryFile, max, Directory.Exists);
    }

    /// <summary>Old status records, and the launch markers of processes that ended.</summary>
    public int Prune(TimeSpan retention, DateTimeOffset now)
    {
        return _status.Prune(retention, now) + _markers.RemoveWhere(pid => !_probe.IsAlive(pid, null, null));
    }
}