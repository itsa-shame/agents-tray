using AgentsTray.Core.Services.Sessions;
using AgentsTray.Core.Services.Sessions.Helpers;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Agents;

namespace AgentsTray.UI.Presentation;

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