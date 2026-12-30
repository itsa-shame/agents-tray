using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

using AgentsToolkit.Protocol.Rpc;
namespace AgentsToolkit.Client.Api;

internal sealed class RemoteSessionsApi(RemoteBackend backend) : ISessionsApi
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel = default)
    {
        return backend.CallAsync<SessionsSnapshot>(BackendProtocol.SessionsScan, RpcArgs.Of("query", query), cancel);
    }

    public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<RecentSession>>(BackendProtocol.SessionsHistory,
            RpcArgs.Of("excludeIds", excludeIds, "max", max), cancel);
    }

    public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<string>>(BackendProtocol.SessionsRecentFolders, RpcArgs.Of("max", max), cancel);
    }

    public Task<SessionFocusOutcome> FocusAsync(string? machineId, int pid, CancellationToken cancel = default)
    {
        return backend.CallAsync<SessionFocusOutcome>(BackendProtocol.SessionsFocus,
            RpcArgs.Of("machineId", machineId, "pid", pid), cancel);
    }

    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return backend.CallAsync<SessionStopOutcome>(BackendProtocol.SessionsStop, RpcArgs.Of("stop", stop));
    }

    public Task<LaunchOutcome> AttachAsync(string? machineId, int pid)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.SessionsAttach,
            RpcArgs.Of("machineId", machineId, "pid", pid));
    }
}
