using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
