using AgentsTray.Domain.Toolkit;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.resolve</c>: <see cref="IToolkitApi" />'s ResolveAsync.</summary>
internal sealed class ToolkitResolveEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitResolve;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ResolveAsync(parameters.Optional<Dictionary<string, string>>("choices") ?? [], cancel);
    }
}
