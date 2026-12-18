using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.clearHistory</c>: <see cref="IToolkitApi" />'s ClearHistoryAsync.</summary>
internal sealed class ToolkitClearHistoryEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitClearHistory;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ClearHistoryAsync(cancel);
    }
}
