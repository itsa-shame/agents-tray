using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>One scan of every agent read, at one moment.</summary>
/// <param name="Scan">Every agent's live sessions (newest first), the status records read, and what could not be read.</param>
/// <param name="Usage">The limits of each subscription, by subscription id.</param>
/// <param name="MainPlan">Claude's main subscription's plan, from its credentials.</param>
/// <param name="Installed">The agents whose executable is found.</param>
/// <param name="SignedIn">The installed agents whose CLI is signed in (a login on disk, or limit data seen).</param>
/// <param name="Scans">Each agent's own scan, for its recent sessions of the same moment.</param>
public sealed record SessionsScan(
    ScanResult Scan,
    IReadOnlyDictionary<string, AccountUsage> Usage,
    string? MainPlan,
    IReadOnlyList<AgentKind> Installed,
    IReadOnlyList<AgentKind> SignedIn,
    IReadOnlyList<AgentScan> Scans,
    DateTimeOffset Now)
{
    /// <summary>The signed-in Claude subscriptions in folders of their own, by id, with their plan (<see cref="AgentScan.Plans" />).</summary>
    public IReadOnlyDictionary<string, string> Plans { get; init; } = new Dictionary<string, string>();
}