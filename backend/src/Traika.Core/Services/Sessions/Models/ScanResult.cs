using Traika.Core.Services.StatusLine.Models;
using Traika.Domain.Sessions;

namespace Traika.Core.Services.Sessions.Models;

public sealed record ScanResult(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyList<StatusRecord> StatusRecords,
    string? Error);