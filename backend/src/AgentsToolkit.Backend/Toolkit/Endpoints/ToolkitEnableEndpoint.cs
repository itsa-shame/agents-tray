using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.enable</c>: <see cref="IToolkitApi" />'s EnableAsync.</summary>
internal sealed class ToolkitEnableEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitMergeResult>
{
    public override string Method => BackendProtocol.ToolkitEnable;

    protected override Task<ToolkitMergeResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.EnableAsync(parameters.Optional<Dictionary<string, string>>("choices") ?? [], cancel);
    }
}
