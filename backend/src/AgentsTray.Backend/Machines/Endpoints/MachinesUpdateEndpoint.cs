using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.update</c>: <see cref="IMachinesApi" />'s UpdateAsync.</summary>
internal sealed class MachinesUpdateEndpoint(IMachinesApi machines) : RpcEndpoint<MachineRunOutcome>
{
    public override string Method => BackendProtocol.MachinesUpdate;

    protected override Task<MachineRunOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.UpdateAsync(parameters.Get<string>("run"), parameters.Get<string>("machineId"), cancel);
    }
}
