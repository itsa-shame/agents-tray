using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Toolkit.Endpoints;

/// <summary><c>toolkit.undo</c>: <see cref="IToolkitApi" />'s UndoAsync.</summary>
internal sealed class ToolkitUndoEndpoint(IToolkitApi toolkit) : RpcEndpoint<ToolkitUndoResult>
{
    public override string Method => BackendProtocol.ToolkitUndo;

    protected override Task<ToolkitUndoResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.UndoAsync(parameters.Get<string>("id"), cancel);
    }
}
