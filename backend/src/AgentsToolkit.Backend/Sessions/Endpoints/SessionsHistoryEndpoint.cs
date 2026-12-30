using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.history</c>: <see cref="ISessionsApi" />'s HistoryAsync.</summary>
internal sealed class SessionsHistoryEndpoint(ISessionsApi sessions) : RpcEndpoint<IReadOnlyList<RecentSession>>
{
    public override string Method => BackendProtocol.SessionsHistory;

    protected override Task<IReadOnlyList<RecentSession>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.HistoryAsync(parameters.Optional<List<string>>("excludeIds") ?? [], parameters.Get<int>("max"),
            cancel);
    }
}
