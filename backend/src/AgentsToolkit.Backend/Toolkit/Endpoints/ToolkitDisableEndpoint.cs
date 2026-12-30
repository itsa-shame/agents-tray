using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.disable</c>: <see cref="IToolkitApi" />'s DisableAsync.</summary>
internal sealed class ToolkitDisableEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitDisable;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.DisableAsync(cancel);
    }
}
