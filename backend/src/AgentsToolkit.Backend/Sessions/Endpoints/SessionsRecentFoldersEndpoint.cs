using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Sessions.Endpoints;

/// <summary><c>sessions.recentFolders</c>: <see cref="ISessionsApi" />'s RecentFoldersAsync.</summary>
internal sealed class SessionsRecentFoldersEndpoint(ISessionsApi sessions) : RpcEndpoint<IReadOnlyList<string>>
{
    public override string Method => BackendProtocol.SessionsRecentFolders;

    protected override Task<IReadOnlyList<string>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.RecentFoldersAsync(parameters.Get<int>("max"), cancel);
    }
}
