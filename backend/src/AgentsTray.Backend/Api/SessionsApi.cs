using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The sessions API: every read, and what a session's runner is asked, on a thread-pool thread. A session of another
///     machine is refused (<see cref="MachineGuard" />).
/// </summary>
public sealed class SessionsApi(ISessionSource source, RunnerActions runners, SessionStopper stopper,
    MachineGuard machines) : ISessionsApi
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => source.Scan(query), cancel);
    }

    public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => source.History(excludeIds, max), cancel);
    }

    public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => source.RecentFolders(max), cancel);
    }

    public Task<SessionFocusOutcome> FocusAsync(string? machineId, int pid, CancellationToken cancel = default)
    {
        return machines.OnLocal(machineId, () => Task.Run(() => runners.FocusAsync(pid, cancel), cancel));
    }

    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return machines.OnLocal(stop.MachineId,
            () => BackendErrors.RunAsync(() => Task.Run(() => stopper.StopAsync(stop))));
    }
}
