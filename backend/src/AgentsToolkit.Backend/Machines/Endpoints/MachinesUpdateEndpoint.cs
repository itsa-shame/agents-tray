using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.update</c>: <see cref="IMachinesApi" />'s UpdateAsync.</summary>
internal sealed class MachinesUpdateEndpoint(IMachinesApi machines) : RpcEndpoint<MachineRunOutcome>
{
    public override string Method => BackendProtocol.MachinesUpdate;

    protected override Task<MachineRunOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.UpdateAsync(parameters.Get<string>("run"), parameters.Get<string>("machineId"), cancel);
    }
}
