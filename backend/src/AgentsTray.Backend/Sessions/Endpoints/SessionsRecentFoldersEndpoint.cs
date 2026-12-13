using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Sessions.Endpoints;

/// <summary><c>sessions.recentFolders</c>: <see cref="ISessionsApi" />'s RecentFoldersAsync.</summary>
internal sealed class SessionsRecentFoldersEndpoint(ISessionsApi sessions) : RpcEndpoint<IReadOnlyList<string>>
{
    public override string Method => BackendProtocol.SessionsRecentFolders;

    protected override Task<IReadOnlyList<string>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return sessions.RecentFoldersAsync(parameters.Get<int>("max"), cancel);
    }
}
