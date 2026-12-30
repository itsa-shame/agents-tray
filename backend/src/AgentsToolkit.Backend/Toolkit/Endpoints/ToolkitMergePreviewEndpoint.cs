using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.mergePreview</c>: <see cref="IToolkitApi" />'s MergePreviewAsync.</summary>
internal sealed class ToolkitMergePreviewEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitPreviewInfo>
{
    public override string Method => BackendProtocol.ToolkitMergePreview;

    protected override Task<ToolkitPreviewInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.MergePreviewAsync(MachineParameter.Of(parameters), parameters.Optional<string>("joining"),
            parameters.Optional<Dictionary<string, string>>("choices"), cancel);
    }
}
