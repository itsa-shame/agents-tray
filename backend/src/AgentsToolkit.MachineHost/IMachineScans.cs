using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.MachineHost;

/// <summary>What a machine reads of its agents' sessions: the active ones with the limits, and the finished ones.</summary>
public interface IMachineScans
{
    /// <summary>
    ///     One scan of every agent; a session that a runner of the tray's tmux serves carries that session's launch, so
    ///     the backend that reaches this machine knows which terminal there shows it.
    /// </summary>
    Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel);

    Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel);
}
