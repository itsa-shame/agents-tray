using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Codex;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>
///     Codex's sessions: every interactive codex process matched to the rollout it writes, in every subscription's
///     Codex folder; the limits come from the newest rollouts, the finished sessions from the rollouts.
/// </summary>
public sealed class CodexSessions : IAgentSessions
{
    public bool ScannedWhenNotInstalled => false;

    private readonly CodexSessionScanner _scanner;

    /// <param name="defaultHome">The folder a codex process without CODEX_HOME uses (~/.codex).</param>
    public CodexSessions(CodexPaths paths, string defaultHome, SessionSources sources)
    {
        _scanner = new CodexSessionScanner(() => Homes(paths, sources), sources.Processes, sources.Os, defaultHome);
    }

    public AgentScan Scan(DateTimeOffset now)
    {
        var scan = _scanner.Scan(now);
        var usage = new Dictionary<string, AccountUsage>();
        foreach (var (accountId, limits) in scan.RateLimits)
            if (UsageAggregator.Codex(accountId, limits, now) is { } limit)
                usage[accountId] = limit;

        return new AgentScan(AgentKind.Codex, scan.Sessions, usage);
    }

    public IReadOnlyList<RecentSession> Recent(AgentScan scan, IReadOnlySet<string> excludeIds, int max)
    {
        return _scanner.Recent(excludeIds, max);
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return _scanner.History(excludeIds, max);
    }

    public IReadOnlyDictionary<string, string> Owners()
    {
        return _scanner.Owners();
    }

    public IReadOnlyList<string> RecentFolders(int max)
    {
        return [];
    }

    public int Prune(TimeSpan retention, DateTimeOffset now)
    {
        return 0;
    }

    /// <summary>Every subscription's Codex folder, the main one first; the main one alone before any is known.</summary>
    private static IReadOnlyList<CodexHome> Homes(CodexPaths main, SessionSources sources)
    {
        var folders = sources.Folders(AgentKind.Codex);
        return folders.Count == 0
            ? [new CodexHome(AccountsState.CodexMainId, main)]
            : folders.Select(folder => new CodexHome(folder.AccountId, new CodexPaths(folder.Path))).ToList();
    }
}