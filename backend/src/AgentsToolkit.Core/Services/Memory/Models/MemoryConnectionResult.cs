using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Models;

/// <summary>What a reconcile did to one subscription's folder.</summary>
/// <param name="Error">Why the folder could not be brought to what was wanted; null when it was.</param>
public sealed record MemoryConnectionResult(
    AgentKind Agent,
    string AccountId,
    string Folder,
    bool Wanted,
    MemoryConnectionOutcome Outcome,
    string? Error = null);
