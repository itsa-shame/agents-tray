using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The sessions API: every read, and what a session's runner is asked, on a thread-pool thread. A scan and the history
///     hold every connected server's part too (<see cref="ScanMerge" />), never waited for: each server's next read starts
///     with this computer's, and the answer takes the server's part as it stands when this computer's is ready (the part
///     says when it was read). Stopping a server's session goes to its backend; bringing one forward is the local
///     runner's business (a later stage), so it is refused.
/// </summary>
/// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
public sealed class SessionsApi(ISessionSource source, RunnerActions runners, SessionStopper stopper,
    MachineRouter router, MachineLinks? links, TimeProvider time) : ISessionsApi
{
    public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        var since = time.GetUtcNow();
        var servers = links?.All ?? [];
        foreach (var server in servers) _ = server.RefreshScanAsync(query);

        var local = await BackendErrors.OffThread(() => source.Scan(query), cancel).ConfigureAwait(false);
        var parts = servers
            .Select(server => server.Data.ScanPart(server.Link is not null, query.Detailed, since))
            .OfType<ServerScanPart>();
        return ScanMerge.Merge(local, parts, query);
    }

    public async Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default)
    {
        var servers = links?.All ?? [];
        foreach (var server in servers) _ = server.RefreshHistoryAsync(excludeIds, max);

        var local = await BackendErrors.OffThread(() => source.History(excludeIds, max), cancel).ConfigureAwait(false);
        var parts = servers.Where(server => server.Link is not null)
            .Select(server => server.Data.History)
            .OfType<IReadOnlyList<RecentSession>>();
        return ScanMerge.MergeHistory(local, parts);
    }

    public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default)
    {
        return BackendErrors.OffThread(() => source.RecentFolders(max), cancel);
    }

    public Task<SessionFocusOutcome> FocusAsync(string? machineId, int pid, CancellationToken cancel = default)
    {
        if (MachineRouter.IsLocal(machineId)) return Task.Run(() => runners.FocusAsync(pid, cancel), cancel);

        return Task.FromException<SessionFocusOutcome>(router.Unknown(machineId) ??
                                                       new BackendException(BackendErrorCode.Unsupported,
                                                           "A server's session has no terminal here yet."));
    }

    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return router.Route(stop.MachineId,
            () => BackendErrors.RunAsync(() => Task.Run(() => stopper.StopAsync(stop))),
            (server, _) => server.Sessions.StopAsync(ServerStamps.Unstamp(stop)));
    }
}
