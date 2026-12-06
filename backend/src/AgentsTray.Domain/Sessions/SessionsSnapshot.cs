using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Sessions;

/// <summary>
///     One scan of every agent as a client shows it: the running sessions (or why they could not be read), each
///     subscription's limits, the agents installed and signed in; with <see cref="Detailed" /> also the recent finished
///     sessions and folders (the open card's Recent and folder menus).
/// </summary>
public sealed record SessionsSnapshot(
    IReadOnlyList<ActiveSession> Sessions,
    string? Error,
    IReadOnlyDictionary<string, AccountUsage> Usage,
    string? MainPlan,
    IReadOnlyList<RecentSession> Recent,
    IReadOnlyList<string> RecentFolders,
    bool Detailed,
    DateTimeOffset Now)
{
    /// <summary>The agents the scan read (installed, or Claude either way).</summary>
    public IReadOnlyList<AgentKind> Installed { get; init; } = [AgentKind.Claude];

    public IReadOnlyList<AgentKind> SignedIn { get; init; } = [AgentKind.Claude];

    /// <summary>Whether any agent finds its executable: without one the card offers the Installations page.</summary>
    public bool AnyAgent => Installed.Count > 0;
}
