using AgentsTray.Domain.Sessions;
using AgentsTray.MachineHost.Errors;
using AgentsTray.MachineHost.Runners;
using AgentsTray.MachineHost.Sessions;

namespace AgentsTray.MachineHost.Local;

/// <summary>This machine's sessions from their source, read on a thread-pool thread.</summary>
/// <param name="registry">The attached runners: one that serves a session of the tray's tmux names its launch.</param>
public sealed class LocalMachineScans(ISessionSource source, RunnerRegistry registry) : IMachineScans
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => WithServerLaunches(source.Scan(query)), cancel);
    }

    public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => source.History(excludeIds, max), cancel);
    }

    private SessionsSnapshot WithServerLaunches(SessionsSnapshot scan)
    {
        if (!scan.Sessions.Any(session => registry.ServerLaunchOf(session.Pid) is not null)) return scan;

        return scan with
        {
            Sessions = scan.Sessions
                .Select(session => registry.ServerLaunchOf(session.Pid) is { } launch ? session with { Launch = launch } : session)
                .ToList()
        };
    }
}
