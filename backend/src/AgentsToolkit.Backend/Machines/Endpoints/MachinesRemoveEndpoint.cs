using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.remove</c>: <see cref="IMachinesApi" />'s RemoveAsync.</summary>
internal sealed class MachinesRemoveEndpoint(IMachinesApi machines) : RpcEndpoint
{
    public override string Method => BackendProtocol.MachinesRemove;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.RemoveAsync(parameters.Get<string>("machineId"), cancel);
    }
}
