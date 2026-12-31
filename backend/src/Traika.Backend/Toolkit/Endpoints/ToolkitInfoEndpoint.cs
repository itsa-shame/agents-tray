using Traika.Domain.Toolkit;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.info</c>: <see cref="IToolkitApi" />'s InfoAsync.</summary>
internal sealed class ToolkitInfoEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitInfo;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.InfoAsync(cancel);
    }
}
