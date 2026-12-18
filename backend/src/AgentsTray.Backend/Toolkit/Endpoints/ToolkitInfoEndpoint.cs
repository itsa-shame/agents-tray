using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.info</c>: <see cref="IToolkitApi" />'s InfoAsync.</summary>
internal sealed class ToolkitInfoEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitInfo;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.InfoAsync(cancel);
    }
}
