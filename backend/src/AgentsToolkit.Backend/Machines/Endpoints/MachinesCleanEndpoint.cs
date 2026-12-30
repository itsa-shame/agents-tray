using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.clean</c>: <see cref="IMachinesApi" />'s CleanAsync.</summary>
internal sealed class MachinesCleanEndpoint(IMachinesApi machines) : RpcEndpoint<MachineRunOutcome>
{
    public override string Method => BackendProtocol.MachinesClean;

    protected override Task<MachineRunOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.CleanAsync(parameters.Get<string>("run"), parameters.Optional<string>("machineId"),
            parameters.Optional<string>("session"), parameters.Get<CleanData>("data"), cancel);
    }
}
