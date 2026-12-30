using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.change</c>: <see cref="IToolkitApi" />'s ChangeAsync.</summary>
internal sealed class ToolkitChangeEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitChangeInfo>
{
    public override string Method => BackendProtocol.ToolkitChange;

    protected override Task<ToolkitChangeInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ChangeAsync(parameters.Get<string>("id"), cancel);
    }
}
