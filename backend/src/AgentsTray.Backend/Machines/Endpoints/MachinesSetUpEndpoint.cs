using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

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
