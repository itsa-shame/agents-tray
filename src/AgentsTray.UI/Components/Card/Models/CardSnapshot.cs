using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Agents;

namespace AgentsTray.UI.Components.Card.Models;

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