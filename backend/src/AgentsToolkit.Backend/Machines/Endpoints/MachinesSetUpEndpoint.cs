using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.setUp</c>: <see cref="IMachinesApi" />'s SetUpAsync.</summary>
internal sealed class MachinesSetUpEndpoint(IMachinesApi machines) : RpcEndpoint<MachineRunOutcome>
{
    public override string Method => BackendProtocol.MachinesSetUp;

    protected override Task<MachineRunOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.SetUpAsync(parameters.Get<string>("run"), parameters.Get<string>("session"),
            parameters.Get<SetupRequest>("request"), cancel);
    }
}
