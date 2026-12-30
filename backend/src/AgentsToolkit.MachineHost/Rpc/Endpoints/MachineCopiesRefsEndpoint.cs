using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.refs</c>: <see cref="IMachineCopies" />'s RefsAsync.</summary>
internal sealed class MachineCopiesRefsEndpoint(IMachineCopies copies) : RpcEndpoint<CopyRefs>
{
    public override string Method => MachineProtocol.CopiesRefs;

    protected override Task<CopyRefs> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.RefsAsync(parameters.Get<string>("name"), cancel);
    }
}
