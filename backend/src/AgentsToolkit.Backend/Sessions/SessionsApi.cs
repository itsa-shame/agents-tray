using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.MachineHost.Sessions;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Sessions;

/// <summary>
///     The sessions API: every read, and what a session's runner is asked, on a thread-pool thread. A scan and the history
///     hold every connected server's part too (<see cref="ScanMerge" />), never waited for: each server's next read starts
///     with this computer's, and the answer takes the server's part as it stands when this computer's is ready (the part
///     says when it was read). A server's session in the tray's tmux carries its launch (the machine names it from the
///     session's runner) and, here, whether a local terminal shows it (<see cref="ActiveSession.Detached" />). Focus of
///     such a session is its local runner's, attaching again opens a terminal (<see cref="ServerLaunches" />), and a stop
///     goes to the session's machine (<see cref="IMachineSessions" />), then ends the local runner that showed it.
/// </summary>
/// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
/// <param name="serverLaunches">Launches on servers; null where there are none.</param>
/// <param name="folders">
///     The folder mappings, told of a server's agent ending its turn (a flush and an exchange follow); null where
///     there are none.
/// </param>
/// <param name="access">What the servers may have, told of the sessions that ended; null where there are none.</param>
internal sealed class SessionsApi(ISessionSource source, RunnerRegistry registry, RunnerActions runners,
    MachineHosts hosts, MachineRouter router, MachineLinks? links, TimeProvider time,
    ServerLaunches? serverLaunches = null, FolderSync? folders = null, ServerAccess? access = null) : ISessionsApi
{
    public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        var since = time.GetUtcNow();
        var servers = links?.All ?? [];
        foreach (var server in servers) _ = server.RefreshScanAsync(query);

        var local = await hosts.Local.Scans.ScanAsync(query, cancel).ConfigureAwait(false);
        var parts = servers
            .Select(server => server.Data.ScanPart(server.Link is not null, query.Detailed, since))
            .OfType<ServerScanPart>();
        var merged = WithDetachedMarks(ScanMerge.Merge(local, parts, query));
        folders?.ObserveSessions(merged.Sessions);
        foreach (var server in servers.Where(server => server.Link is not null))
            if (server.Data is { Scan: { Error: null } scan, ScanReadAt: { } readAt })
                access?.Observe(server.Data.MachineId, readAt, scan.Sessions);

        return merged;
    }

    public async Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default)
    {
        var servers = links?.All ?? [];
        foreach (var server in servers) _ = server.RefreshHistoryAsync(excludeIds, max);

        var local = await hosts.Local.Scans.HistoryAsync(excludeIds, max, cancel).ConfigureAwait(false);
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

        if (router.Unknown(machineId) is { } unknown) return Task.FromException<SessionFocusOutcome>(unknown);

        return serverLaunches?.SessionOf(machineId!, pid) is { Launch: { } launch }
            ? Task.Run(() => runners.FocusRemoteAsync(machineId!, launch, cancel), cancel)
            : Task.FromResult(SessionFocusOutcome.NotHandled);
    }

    public async Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        var launch = MachineRouter.IsLocal(stop.MachineId) ? null : serverLaunches?.SessionOf(stop.MachineId!, stop.Pid)?.Launch;
        var outcome = await hosts.Sessions(stop.MachineId).StopAsync(stop).ConfigureAwait(false);
        if (launch is not null && outcome is SessionStopOutcome.Stopped or SessionStopOutcome.NotRunning)
            await runners.StopRemoteAsync(stop.MachineId!, launch).ConfigureAwait(false);

        return outcome;
    }

    public Task<LaunchOutcome> AttachAsync(string? machineId, int pid)
    {
        if (MachineRouter.IsLocal(machineId))
            return Task.FromException<LaunchOutcome>(new BackendException(BackendErrorCode.InvalidArgument,
                "A session of this computer runs in its own terminal; there is nothing to attach to."));

        if (serverLaunches is null)
            return Task.FromException<LaunchOutcome>(router.Unknown(machineId) ??
                                                     new BackendException(BackendErrorCode.Unsupported,
                                                         "This backend opens no terminals for a server's sessions."));

        return BackendErrors.Now(() => serverLaunches.Attach(machineId!, pid));
    }

    /// <summary>A server's session in the tray's tmux that no local runner shows is detached.</summary>
    private SessionsSnapshot WithDetachedMarks(SessionsSnapshot scan)
    {
        if (links is null || !scan.Sessions.Any(session => session is { MachineId: not null, Launch: not null })) return scan;

        return scan with
        {
            Sessions = scan.Sessions.Select(session => session is { MachineId: { } machine, Launch: { } launch }
                    ? session with { Detached = registry.Shows(machine, launch) ? null : true }
                    : session)
                .ToList()
        };
    }
}
