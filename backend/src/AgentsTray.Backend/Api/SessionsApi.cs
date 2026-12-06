using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Sessions;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>The sessions API: every read on a thread-pool thread.</summary>
public sealed class SessionsApi(ISessionSource source, SessionStopper stopper) : ISessionsApi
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

    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return BackendErrors.OffThread(() => stopper.Stop(stop));
    }
}
