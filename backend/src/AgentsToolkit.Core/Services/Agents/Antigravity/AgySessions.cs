using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Antigravity;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     The Antigravity CLI's sessions: the status line's records whose agent process still runs, plus agy processes
///     without one; the records also give the quota per subscription and the finished conversations.
/// </summary>
public sealed class AgySessions : IAgentSessions
{
    public bool ScannedWhenNotInstalled => false;

    private readonly AgySessionScanner _scanner;
    private readonly AgyStatusStore _store;

    public AgySessions(AntigravityPaths paths, SessionSources sources)
    {
        _store = new AgyStatusStore(sources.App.AntigravityDir);
        _scanner = new AgySessionScanner(() => Homes(paths, sources), _store, sources.Processes, sources.Probe,
            sources.Os);
    }

    public AgentScan Scan(DateTimeOffset now)
    {
        var scan = _scanner.Scan(now);
        var usage = new Dictionary<string, AccountUsage>();
        foreach (var (accountId, record) in scan.LatestQuota)
            if (UsageAggregator.Antigravity(accountId, record, now) is { } quota)
                usage[accountId] = quota;

        return new RecordsScan(scan.Sessions, usage, scan.Records);
    }

    /// <summary>The scan's records when it is one of these; read again otherwise.</summary>
    public IReadOnlyList<RecentSession> Recent(AgentScan scan, IReadOnlySet<string> excludeIds, int max)
    {
        return _scanner.Recent(scan is RecordsScan read ? read.Records : _scanner.Records(), excludeIds, max);
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return _scanner.Recent(_scanner.Records(), excludeIds, max);
    }

    public IReadOnlyDictionary<string, string> Owners()
    {
        return new Dictionary<string, string>();
    }

    public IReadOnlyList<string> RecentFolders(int max)
    {
        return [];
    }

    public int Prune(TimeSpan retention, DateTimeOffset now)
    {
        return _store.Prune(retention, now);
    }

    /// <summary>Every subscription's folder, the main one first; the main one alone before any is known.</summary>
    private static IReadOnlyList<AntigravityHome> Homes(AntigravityPaths main, SessionSources sources)
    {
        var folders = sources.Folders(AgentKind.Antigravity);
        return folders.Count == 0
            ? [new AntigravityHome(AccountsState.AntigravityMainId, main)]
            : folders.Select(folder => new AntigravityHome(folder.AccountId, new AntigravityPaths(folder.Path)))
                .ToList();
    }

    /// <summary>A scan with the records it read, for the recent conversations of the same moment.</summary>
    private sealed record RecordsScan(
        IReadOnlyList<ActiveSession> Sessions,
        IReadOnlyDictionary<string, AccountUsage> Usage,
        IReadOnlyList<AgyStatusRecord> Records) : AgentScan(AgentKind.Antigravity, Sessions, Usage);
}