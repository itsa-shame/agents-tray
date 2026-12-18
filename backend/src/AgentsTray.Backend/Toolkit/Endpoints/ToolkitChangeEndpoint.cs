using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.change</c>: <see cref="IToolkitApi" />'s ChangeAsync.</summary>
internal sealed class ToolkitChangeEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitChangeInfo>
{
    public override string Method => BackendProtocol.ToolkitChange;

    protected override Task<ToolkitChangeInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ChangeAsync(parameters.Get<string>("id"), cancel);
    }
}
