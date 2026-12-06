using AgentsTray.Core.Services.StatusLine.Models;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Core.Services.Sessions.Models;

/// <param name="LatestQuota">The newest record with quota of each subscription that has one, by account id.</param>
public sealed record AgyScan(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyList<AgyStatusRecord> Records,
    IReadOnlyDictionary<string, AgyStatusRecord> LatestQuota);