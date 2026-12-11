using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The sessions API: every read, and what a session's runner is asked, on a thread-pool thread. A scan and the history
///     hold every connected server's part too (<see cref="ScanMerge" />), never waited for: each server's next read starts
///     with this computer's, and the answer takes the server's part as it stands when this computer's is ready (the part
///     says when it was read). A server's session in the tray's tmux carries its launch (a server's backend names it from
///     the session's runner) and, here, whether a local terminal shows it (<see cref="ActiveSession.Detached" />). Focus of
///     such a session is its local runner's, attaching again opens a terminal (<see cref="ServerLaunches" />), and a stop
///     goes to the server's backend, then ends the local runner that showed it.
/// </summary>
/// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
/// <param name="servers">Launches on servers; null where there are none.</param>
public sealed class SessionsApi(ISessionSource source, RunnerRegistry registry, RunnerActions runners,
    SessionStopper stopper, MachineRouter router, MachineLinks? links, TimeProvider time) : ISessionsApi
{
    internal ServerLaunches? Servers { get; init; }

    /// <summary>The folder mappings, told of a server's agent ending its turn (a flush and an exchange follow).</summary>
    internal Folders.FolderSync? Folders { get; init; }

    public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        var since = time.GetUtcNow();
        var servers = links?.All ?? [];
        foreach (var server in servers) _ = server.RefreshScanAsync(query);

        var local = await BackendErrors.OffThread(() => WithServerLaunches(source.Scan(query)), cancel)
            .ConfigureAwait(false);
        var parts = servers
            .Select(server => server.Data.ScanPart(server.Link is not null, query.Detailed, since))
            .OfType<ServerScanPart>();
        var merged = WithDetachedMarks(ScanMerge.Merge(local, parts, query));
        Folders?.ObserveSessions(merged.Sessions);
        return merged;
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

        if (router.Unknown(machineId) is { } unknown) return Task.FromException<SessionFocusOutcome>(unknown);

        return Servers?.SessionOf(machineId!, pid) is { Launch: { } launch }
            ? Task.Run(() => runners.FocusRemoteAsync(machineId!, launch, cancel), cancel)
            : Task.FromResult(SessionFocusOutcome.NotHandled);
    }

    public async Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        var launch = MachineRouter.IsLocal(stop.MachineId) ? null : Servers?.SessionOf(stop.MachineId!, stop.Pid)?.Launch;
        var outcome = await router.Route(stop.MachineId,
            () => BackendErrors.RunAsync(() => Task.Run(() => stopper.StopAsync(stop))),
            (server, _) => server.Sessions.StopAsync(ServerStamps.Unstamp(stop))).ConfigureAwait(false);
        if (launch is not null && outcome is SessionStopOutcome.Stopped or SessionStopOutcome.NotRunning)
            await runners.StopRemoteAsync(stop.MachineId!, launch).ConfigureAwait(false);

        return outcome;
    }

    public Task<LaunchOutcome> AttachAsync(string? machineId, int pid)
    {
        if (MachineRouter.IsLocal(machineId))
            return Task.FromException<LaunchOutcome>(new BackendException(BackendErrorCode.InvalidArgument,
                "A session of this computer runs in its own terminal; there is nothing to attach to."));

        if (Servers is not { } servers)
            return Task.FromException<LaunchOutcome>(router.Unknown(machineId) ??
                                                     new BackendException(BackendErrorCode.Unsupported,
                                                         "This backend opens no terminals for a server's sessions."));

        return BackendErrors.Now(() => servers.Attach(machineId!, pid));
    }

    /// <summary>
    ///     A server's backend: each session that a runner of the tray's tmux serves carries that session's launch, so the
    ///     local backend knows which terminal there shows it.
    /// </summary>
    private SessionsSnapshot WithServerLaunches(SessionsSnapshot scan)
    {
        if (links is not null || scan.Sessions.Count == 0) return scan;

        return scan with
        {
            Sessions = scan.Sessions
                .Select(session => registry.ServerLaunchOf(session.Pid) is { } launch ? session with { Launch = launch } : session)
                .ToList()
        };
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
