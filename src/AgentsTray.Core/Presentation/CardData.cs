using System.ComponentModel;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Sessions.Antigravity;
using AgentsTray.Core.Sessions.Codex;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Core.Usage;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Presentation;

/// <summary>Everything the card and the tray icon show, read at one moment.</summary>
public sealed record CardSnapshot(
    ScanResult Scan,
    IReadOnlyDictionary<string, AccountUsage> Usage,
    string? MainPlan,
    IReadOnlyList<RecentSession> Recent,
    IReadOnlyList<string> RecentFolders,
    bool Detailed,
    DateTimeOffset Now)
{
    /// <summary>
    ///     The agents installed on this machine: their executable is found, the way "New agent" looks for it. Each one's
    ///     subscriptions get tiles.
    /// </summary>
    public IReadOnlyList<AgentKind> Agents { get; init; } = [AgentKind.Claude];

    /// <summary>
    ///     The installed agents whose CLI is signed in (a login on disk, or limit data seen): "+" adds subscriptions for
    ///     them, else signs in.
    /// </summary>
    public IReadOnlyList<AgentKind> SignedIn { get; init; } = [AgentKind.Claude];

    /// <summary>
    ///     Some agent is installed. False: the card shows no tiles and no launch line, only the way to Installations, where
    ///     agents can be installed.
    /// </summary>
    public bool AnyAgent => Agents.Count > 0;
}

/// <summary>Where the card's data comes from: the live files, or made-up data for screenshots.</summary>
public interface ICardDataSource
{
    /// <summary>Detailed snapshots (card open) also list recent sessions and folders. Runs on a background thread.</summary>
    CardSnapshot Load(bool detailed);

    /// <summary>
    ///     Every finished session of every agent (newest first, without <paramref name="excludeIds" />), for the session
    ///     search. Runs on a background thread.
    /// </summary>
    IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds);

    /// <summary>Drops stale records; runs once at startup on a background thread.</summary>
    void Housekeeping();
}

/// <summary>Where Codex and Antigravity keep their files and how their processes are found.</summary>
/// <param name="Codex">Codex's own folder: the main Codex subscription's.</param>
public sealed record OtherAgentSources(
    CodexPaths Codex,
    AntigravityPaths Antigravity,
    IProcessLister Processes,
    HostOs Os,
    Func<AgentKind, bool> IsInstalled)
{
    /// <summary>The Codex folders of every Codex subscription, the main one first; null = the main one only.</summary>
    public Func<IReadOnlyList<CodexHome>>? CodexHomes { get; init; }

    /// <summary>The folder a codex process without CODEX_HOME uses (~/.codex); null = <see cref="Codex" />.</summary>
    public string? DefaultCodexHome { get; init; }

    /// <summary>The folders of every Antigravity subscription, the main one first; null = the main one only.</summary>
    public Func<IReadOnlyList<AntigravityHome>>? AntigravityHomes { get; init; }

    /// <summary>
    ///     An agent counts as installed when its executable is found the way "New agent" looks for it
    ///     (<see cref="AgentLocator.FindDefault" />); a data folder left behind by an uninstalled agent does not count.
    /// </summary>
    public static OtherAgentSources Default(HostOs os)
    {
        return new OtherAgentSources(CodexPaths.Default(), AntigravityPaths.Default(),
            new SystemProcessLister(ProcessInspectors.For(os)),
            os,
            kind => AgentLocator.FindDefault(kind) is not null)
        {
            DefaultCodexHome = CodexPaths.Resolve(null, Host.HomeDirectory()).Home
        };
    }
}

/// <summary>Reads sessions, status-line records and history from the agents' and the app's folders.</summary>
public sealed class CardDataLoader : ICardDataSource
{
    public const int RecentSessionCount = 5;
    public const int RecentFolderCount = 8;

    /// <summary>The most sessions per agent the search reads.</summary>
    public const int HistoryCount = 500;

    private static readonly TimeSpan StatusRetention = TimeSpan.FromDays(14);
    private static readonly TimeSpan InstalledCheckInterval = TimeSpan.FromMinutes(1);
    private readonly AgySessionScanner? _agy;
    private readonly AgyStatusStore _agyStore;
    private readonly TranscriptCache _cache = new();

    private readonly ClaudePaths _claude;
    private readonly Func<DateTimeOffset> _clock;
    private readonly CodexSessionScanner? _codex;
    private readonly ILogger<CardDataLoader> _logger;
    private readonly LaunchMarkerStore _markers;
    private readonly OtherAgentSources? _others;
    private readonly IProcessProbe _probe;
    private readonly SessionScanner _scanner;
    private readonly StatusStore _status;
    private IReadOnlyList<AgentKind> _installed = [AgentKind.Claude];
    private DateTimeOffset _installedCheckedAt = DateTimeOffset.MinValue;

    /// <param name="others">Codex and Antigravity; null reads Claude only.</param>
    public CardDataLoader(ClaudePaths claude, AppPaths app, IProcessProbe probe, ILogger<CardDataLoader> logger,
        Func<DateTimeOffset>? clock = null,
        OtherAgentSources? others = null)
    {
        _claude = claude;
        _probe = probe;
        _logger = logger;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _status = new StatusStore(app.StatusDir);
        _markers = new LaunchMarkerStore(app.LaunchDir);
        _agyStore = new AgyStatusStore(app.AntigravityDir);
        _scanner = new SessionScanner(claude, _status, _markers, probe, _cache);
        _others = others;
        if (others is not null)
        {
            _codex = new CodexSessionScanner(
                others.CodexHomes ?? (() => [new CodexHome(AccountsState.CodexMainId, others.Codex)]),
                others.Processes,
                others.Os,
                others.DefaultCodexHome ?? others.Codex.Home);
            _agy = new AgySessionScanner(
                others.AntigravityHomes ?? (() =>
                    [new AntigravityHome(AccountsState.AntigravityMainId, others.Antigravity)]),
                _agyStore,
                others.Processes,
                probe,
                others.Os);
        }
    }

    public CardSnapshot Load(bool detailed)
    {
        var now = _clock();
        var agents = Installed(now);
        var scan = _scanner.Scan();
        if (scan.Error is not null) _logger.LogError("scan: {Error}", scan.Error);

        var usage = new Dictionary<string, AccountUsage>(UsageAggregator.Latest(scan.StatusRecords, now));
        var codex = agents.Contains(AgentKind.Codex) ? Guard("codex", () => _codex!.Scan(now)) : null;
        var agy = agents.Contains(AgentKind.Antigravity) ? Guard("antigravity", () => _agy!.Scan(now)) : null;
        foreach (var (accountId, limits) in codex?.RateLimits ?? new Dictionary<string, CodexRateLimits>())
            if (UsageAggregator.Codex(accountId, limits, now) is { } codexUsage)
                usage[accountId] = codexUsage;

        foreach (var (accountId, record) in agy?.LatestQuota ?? new Dictionary<string, AgyStatusRecord>())
            if (UsageAggregator.Antigravity(accountId, record, now) is { } agyUsage)
                usage[accountId] = agyUsage;

        var sessions = scan.Sessions
            .Concat(codex?.Sessions ?? [])
            .Concat(agy?.Sessions ?? [])
            .OrderByDescending(session => session.StartedAt)
            .ThenBy(session => session.Pid)
            .ToList();
        var merged = scan with { Sessions = sessions };
        var plan = PlanLabel.FromCredentialsFile(_claude.CredentialsFile);
        var signedIn = SignedIn(agents, usage);
        if (!detailed)
            return new CardSnapshot(merged, usage, plan, [], [], false, now) { Agents = agents, SignedIn = signedIn };

        var active = sessions.Select(s => s.SessionId).ToHashSet();
        var recent = RecentSessionFinder.Find(_claude.ProjectsDir, active, RecentSessionCount, _cache)
            .Concat(codex is null ? [] : Guard("codex recent", () => _codex!.Recent(active, RecentSessionCount)) ?? [])
            .Concat(agy is null ? [] : _agy!.Recent(agy.Records, active, RecentSessionCount))
            .OrderByDescending(session => session.LastActivity)
            .Take(RecentSessionCount)
            .ToList();
        var folders = RecentFolders.Read(_claude.HistoryFile, RecentFolderCount, Directory.Exists)
            .Concat(recent.Select(session => session.Cwd).Where(Directory.Exists))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(RecentFolderCount)
            .ToList();
        return new CardSnapshot(merged, usage, plan, recent, folders, true, now)
            { Agents = agents, SignedIn = signedIn };
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds)
    {
        var agents = Installed(_clock());
        var claude = RecentSessionFinder.Find(_claude.ProjectsDir, excludeIds, HistoryCount, _cache);
        var codex = agents.Contains(AgentKind.Codex)
            ? Guard("codex history", () => _codex!.History(excludeIds, HistoryCount))
            : null;
        var agy = agents.Contains(AgentKind.Antigravity)
            ? Guard("antigravity history", () => _agy!.Recent(_agy.Records(), excludeIds, HistoryCount))
            : null;
        return claude
            .Concat(codex ?? [])
            .Concat(agy ?? [])
            .OrderByDescending(session => session.LastActivity)
            .ToList();
    }

    /// <summary>Drops status records older than two weeks and launch markers of finished processes.</summary>
    public void Housekeeping()
    {
        try
        {
            var now = _clock();
            var pruned = _status.Prune(StatusRetention, now) + _agyStore.Prune(StatusRetention, now);
            var markers = _markers.RemoveWhere(pid => !_probe.IsAlive(pid, null, null));
            if (pruned + markers > 0)
                _logger.LogInformation("housekeeping: removed {Records} status records and {Markers} launch markers",
                    pruned, markers);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "housekeeping failed");
        }
    }

    /// <summary>
    ///     The agents whose executable is found. Looking touches every PATH folder, so the answer is kept for a minute;
    ///     without
    ///     Codex and Antigravity sources (Claude only) Claude counts as installed.
    /// </summary>
    private IReadOnlyList<AgentKind> Installed(DateTimeOffset now)
    {
        if (_others is null || now - _installedCheckedAt < InstalledCheckInterval) return _installed;

        _installed = AgentKinds.All.Where(_others.IsInstalled).ToList();
        _installedCheckedAt = now;
        return _installed;
    }

    /// <summary>Checked on every load (a few file probes), so a fresh sign-in shows up at the next refresh.</summary>
    private List<AgentKind> SignedIn(IReadOnlyList<AgentKind> agents, IReadOnlyDictionary<string, AccountUsage> usage)
    {
        return agents.Where(agent => agent == AgentKind.Claude
                                     || usage.ContainsKey(AgentKinds.LoginId(agent))
                                     || (_others is not null &&
                                         AgentLogins.IsSignedIn(agent, _others.Codex, _others.Antigravity)))
            .ToList();
    }

    /// <summary>A failure reading one agent must not hide the others.</summary>
    private T? Guard<T>(string what, Func<T> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException
                                          or Win32Exception)
        {
            _logger.LogError(error, "scan {What} failed", what);
            return null;
        }
    }
}