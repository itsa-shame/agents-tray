using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Sessions;

/// <summary>
///     A server's part of the local backend's scan: its sessions, its subscriptions' usage (by key), its recent sessions
///     (a detailed scan) and what it has installed and signed in (<see cref="ServerScan" />), all stamped with its machine.
/// </summary>
public sealed record ServerScanPart(
    IReadOnlyList<ActiveSession> Sessions,
    IReadOnlyDictionary<string, AccountUsage> Usage,
    IReadOnlyList<RecentSession> Recent,
    ServerScan Server);
