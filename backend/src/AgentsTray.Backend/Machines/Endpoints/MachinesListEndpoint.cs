using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.list</c>: <see cref="IMachinesApi" />'s ListAsync.</summary>
internal sealed class MachinesListEndpoint(IMachinesApi machines) : RpcEndpoint<IReadOnlyList<Machine>>
{
    public override string Method => BackendProtocol.MachinesList;

    protected override Task<IReadOnlyList<Machine>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.ListAsync(cancel);
    }
}
