using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.setAside</c>: <see cref="IMachineCopies" />'s SetAsideAsync.</summary>
internal sealed class MachineCopiesSetAsideEndpoint(IMachineCopies copies) : RpcEndpoint<string>
{
    public override string Method => MachineProtocol.CopiesSetAside;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.SetAsideAsync(parameters.Get<string>("name"), parameters.Get<string>("path"), cancel);
    }
}
