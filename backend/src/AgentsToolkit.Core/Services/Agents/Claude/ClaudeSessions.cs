using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Helpers;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>
///     Claude Code's sessions in every Claude folder (the main one, each subscription's own): the session files with
///     their transcripts and the status line's records (limits per subscription), the finished sessions in the projects
///     folders (each with its folder's subscription, so Resume runs there), the folders of the prompt histories, and
///     each folder subscription's sign-in and plan.
/// </summary>
public sealed class ClaudeSessions : IAgentSessions
{
    public bool ScannedWhenNotInstalled => true;

    private readonly TranscriptCache _cache;
    private readonly LaunchMarkerStore _markers;
    private readonly ClaudePaths _paths;
    private readonly IProcessProbe _probe;
    private readonly SessionScanner _scanner;
    private readonly SessionSources _sources;
    private readonly StatusStore _status;

    public ClaudeSessions(ClaudePaths paths, SessionSources sources)
    {
        _paths = paths;
        _sources = sources;
        _cache = sources.Cache;
        _probe = sources.Probe;
        _status = new StatusStore(sources.App.StatusDir);
        _markers = new LaunchMarkerStore(sources.App.LaunchDir);
        _scanner = new SessionScanner(Homes, _status, _markers, sources.Probe, sources.Cache);
    }

    public AgentScan Scan(DateTimeOffset now)
    {
        var scan = _scanner.Scan();
        return new AgentScan(AgentKind.Claude, scan.Sessions, UsageAggregator.Latest(scan.StatusRecords, now))
        {
            StatusRecords = scan.StatusRecords,
            Error = scan.Error,
            MainPlan = PlanLabel.FromCredentialsFile(_paths.CredentialsFile),
            Plans = FolderPlans()
        };
    }

    public IReadOnlyList<RecentSession> Recent(AgentScan scan, IReadOnlySet<string> excludeIds, int max)
    {
        return History(excludeIds, max);
    }

    /// <summary>The newest finished sessions of every folder; one in a subscription's folder carries its id.</summary>
    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return Homes()
            .SelectMany(home => RecentSessionFinder.Find(home.Paths.ProjectsDir, excludeIds, max, _cache)
                .Select(session => home.AccountId == AccountsState.MainId
                    ? session
                    : session with { AccountId = home.AccountId }))
            .OrderByDescending(session => session.LastActivity)
            .Take(max)
            .ToList();
    }

    public IReadOnlyDictionary<string, string> Owners()
    {
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var home in Homes())
        foreach (var sessionId in RecentSessionFinder.SessionIds(home.Paths.ProjectsDir))
            owners.TryAdd(sessionId, home.AccountId);

        return owners;
    }

    /// <summary>The main folder's history first, then each subscription's, without repeats.</summary>
    public IReadOnlyList<string> RecentFolders(int max)
    {
        return Homes()
            .SelectMany(home => Sessions.Helpers.RecentFolders.Read(home.Paths.HistoryFile, max, Directory.Exists))
            .Distinct(StringComparer.Ordinal)
            .Take(max)
            .ToList();
    }

    /// <summary>Old status records, and the launch markers of processes that ended.</summary>
    public int Prune(TimeSpan retention, DateTimeOffset now)
    {
        return _status.Prune(retention, now) + _markers.RemoveWhere(pid => !_probe.IsAlive(pid, null, null));
    }

    /// <summary>The main folder first, then every Claude subscription's own; the main one alone before any is known.</summary>
    private IReadOnlyList<ClaudeHome> Homes()
    {
        var folders = _sources.Folders(AgentKind.Claude);
        return folders.Count == 0
            ? [new ClaudeHome(AccountsState.MainId, _paths)]
            : folders.Select(folder => new ClaudeHome(folder.AccountId,
                    folder.AccountId == AccountsState.MainId ? _paths : new ClaudePaths(folder.Path)))
                .ToList();
    }

    private Dictionary<string, string> FolderPlans()
    {
        var plans = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var home in Homes().Where(home => home.AccountId != AccountsState.MainId))
            if (PlanLabel.FromGlobalConfigFile(home.Paths.GlobalConfigFile) is { } plan)
                plans[home.AccountId] = plan.Length > 0 ? plan : PlanLabel.FromCredentialsFile(home.Paths.CredentialsFile) ?? "";

        return plans;
    }
}
