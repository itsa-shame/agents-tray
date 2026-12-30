using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <param name="RateLimits">The newest limits of each Codex subscription that has any, by account id.</param>
public sealed record CodexScan(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyDictionary<string, CodexRateLimits> RateLimits);