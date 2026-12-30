using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>
///     One scan of one agent: its live sessions and the limits of each subscription it saw, by subscription id; for an
///     agent whose files say more, its status records, a read error and its main subscription's plan.
/// </summary>
public record AgentScan(
    AgentKind Agent,
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyDictionary<string, AccountUsage> Usage)
{
    /// <summary>The status-line records the scan read (Claude's).</summary>
    public IReadOnlyList<StatusRecord> StatusRecords { get; init; } = [];

    /// <summary>What could not be read, for the card's error line; null when everything was.</summary>
    public string? Error { get; init; }

    /// <summary>The main subscription's plan when the agent's files tell it (Claude's credentials).</summary>
    public string? MainPlan { get; init; }

    /// <summary>
    ///     The signed-in Claude subscriptions in folders of their own, by id, with their plan ("" when the folder does
    ///     not tell it). One not listed is not signed in.
    /// </summary>
    public IReadOnlyDictionary<string, string> Plans { get; init; } = new Dictionary<string, string>();
}