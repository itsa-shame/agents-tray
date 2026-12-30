using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.moveRefs</c>: <see cref="IMachineCopies" />'s MoveRefsAsync.</summary>
internal sealed class MachineCopiesMoveRefsEndpoint(IMachineCopies copies) : RpcEndpoint<RefMovesOutcome>
{
    public override string Method => MachineProtocol.CopiesMoveRefs;

    protected override Task<RefMovesOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.MoveRefsAsync(parameters.Get<string>("name"), parameters.Optional<List<RefMove>>("moves") ?? [],
            cancel);
    }
}
