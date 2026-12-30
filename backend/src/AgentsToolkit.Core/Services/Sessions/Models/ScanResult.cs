using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Models;

public sealed record ScanResult(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyList<StatusRecord> StatusRecords,
    string? Error);