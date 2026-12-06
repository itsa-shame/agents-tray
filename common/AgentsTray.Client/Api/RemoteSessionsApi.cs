using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Client.Api;

internal sealed class RemoteSessionsApi(RemoteBackend backend) : ISessionsApi
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        return backend.CallAsync<SessionsSnapshot>(BackendProtocol.SessionsScan, new { query }, cancel);
    }

    public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<RecentSession>>(BackendProtocol.SessionsHistory,
            new { excludeIds, max }, cancel);
    }

    public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<string>>(BackendProtocol.SessionsRecentFolders, new { max }, cancel);
    }

    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return backend.CallAsync<SessionStopOutcome>(BackendProtocol.SessionsStop, new { stop });
    }
}
