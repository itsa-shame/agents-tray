using Traika.Domain.Toolkit;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.undo</c>: <see cref="IToolkitApi" />'s UndoAsync.</summary>
internal sealed class ToolkitUndoEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitUndoResult>
{
    public override string Method => BackendProtocol.ToolkitUndo;

    protected override Task<ToolkitUndoResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.UndoAsync(parameters.Get<string>("id"), cancel);
    }
}
