using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.history</c>: <see cref="IToolkitApi" />'s HistoryAsync.</summary>
internal sealed class ToolkitHistoryEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitHistoryPageInfo>
{
    public override string Method => BackendProtocol.ToolkitHistory;

    /// <summary>The page's size when the client names none.</summary>
    public const int DefaultLimit = 50;

    protected override Task<ToolkitHistoryPageInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.HistoryAsync(parameters.Optional<string>("before"), parameters.Optional<int?>("limit") ?? DefaultLimit,
            parameters.Optional<string>("key"), cancel);
    }
}
