using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.prepare</c>: <see cref="IMachineCopies" />'s PrepareAsync.</summary>
internal sealed class MachineCopiesPrepareEndpoint(IMachineCopies copies) : RpcEndpoint<string>
{
    public override string Method => MachineProtocol.CopiesPrepare;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.PrepareAsync(parameters.Get<string>("name"), parameters.Get<CopySetup>("setup"), cancel);
    }
}
