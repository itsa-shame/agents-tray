using Traika.Domain.Folders;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.refs</c>: <see cref="IMachineCopies" />'s RefsAsync.</summary>
internal sealed class MachineCopiesRefsEndpoint(IMachineCopies copies) : RpcEndpoint<CopyRefs>
{
    public override string Method => MachineProtocol.CopiesRefs;

    protected override Task<CopyRefs> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.RefsAsync(parameters.Get<string>("name"), cancel);
    }
}
