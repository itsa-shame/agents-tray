using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.list</c>: <see cref="IMachinesApi" />'s ListAsync.</summary>
internal sealed class MachinesListEndpoint(IMachinesApi machines) : RpcEndpoint<IReadOnlyList<Machine>>
{
    public override string Method => BackendProtocol.MachinesList;

    protected override Task<IReadOnlyList<Machine>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.ListAsync(cancel);
    }
}
