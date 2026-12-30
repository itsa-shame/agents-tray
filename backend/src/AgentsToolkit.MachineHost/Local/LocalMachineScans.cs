using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.MachineHost.Sessions;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This machine's sessions from their source, read on a thread-pool thread.</summary>
/// <param name="registry">The attached runners: one that serves a session of the tray's tmux names its launch.</param>
/// <param name="headless">The agents run without a terminal, shown among the sessions; null: none can be.</param>
public sealed class LocalMachineScans(ISessionSource source, RunnerRegistry registry, HeadlessRuns? headless = null)
    : IMachineScans
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            var scan = WithServerLaunches(source.Scan(query));
            return headless is null ? scan : HeadlessSessions.In(scan, headless);
        }, cancel);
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
