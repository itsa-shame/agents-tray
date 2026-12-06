using AgentsTray.Core.Services.StatusLine.Models;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Core.Services.Sessions.Models;

public sealed record ScanResult(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyList<StatusRecord> StatusRecords,
    string? Error);