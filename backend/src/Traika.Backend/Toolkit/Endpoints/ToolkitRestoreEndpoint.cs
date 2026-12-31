using Traika.Domain.Toolkit;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.restore</c>: <see cref="IToolkitApi" />'s RestoreAsync.</summary>
internal sealed class ToolkitRestoreEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitInfo>
{
    public override string Method => BackendProtocol.ToolkitRestore;

    protected override Task<ToolkitInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.RestoreAsync(parameters.Get<string>("id"), parameters.Get<string>("key"), cancel);
    }
}
