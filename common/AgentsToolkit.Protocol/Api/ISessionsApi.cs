using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Protocol.Api;

/// <summary>The agents' sessions: a scan of the running ones, the finished ones, bringing one forward, stopping one.</summary>
public interface ISessionsApi
{
    /// <summary>Reads every agent now (the client decides how often: the card asks more often while it is open).</summary>
    Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default);

    /// <summary>Up to <paramref name="max" /> finished sessions per agent, newest first, without <paramref name="excludeIds" />.</summary>
    Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default);

    /// <summary>The folders Claude Code was used in last (its history file), before the first detailed scan.</summary>
    Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default);

    /// <summary>
    ///     Asks the runner of the session whose process is <paramref name="pid" /> on <paramref name="machineId" /> (null =
    ///     this computer) to select its terminal tab; a session started outside the tray has none (not handled: the client
    ///     looks for its window itself).
    /// </summary>
    Task<SessionFocusOutcome> FocusAsync(string? machineId, int pid, CancellationToken cancel = default);

    /// <summary>Ends a session's process and every process it started, on the machine the stop names.</summary>
    Task<SessionStopOutcome> StopAsync(SessionStop stop);

    /// <summary>
    ///     A terminal here (the subscription's launch method) that attaches again to the server's session whose process is
    ///     <paramref name="pid" /> on <paramref name="machineId" />: a session in the tray's tmux that no terminal shows
    ///     (<c>ActiveSession.Detached</c>). Started with a launch id, then <c>launch.settled</c> as for a launch.
    /// </summary>
    Task<LaunchOutcome> AttachAsync(string? machineId, int pid);
}
