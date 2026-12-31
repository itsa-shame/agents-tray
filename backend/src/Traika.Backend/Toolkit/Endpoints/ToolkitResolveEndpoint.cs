using Traika.Domain.Toolkit;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.resolve</c>: <see cref="IToolkitApi" />'s ResolveAsync.</summary>
internal sealed class ToolkitResolveEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitResolve;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ResolveAsync(parameters.Optional<Dictionary<string, string>>("choices") ?? [], cancel);
    }
}
