using AgentsTray.Domain.Folders;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.copies.prepare</c>: <see cref="IMachineCopies" />'s PrepareAsync.</summary>
internal sealed class MachineCopiesPrepareEndpoint(IMachineCopies copies) : RpcEndpoint<string>
{
    public override string Method => MachineProtocol.CopiesPrepare;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return copies.PrepareAsync(parameters.Get<string>("name"), parameters.Get<CopySetup>("setup"), cancel);
    }
}
