using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.probe</c>: <see cref="IMachinesApi" />'s ProbeAsync.</summary>
internal sealed class MachinesProbeEndpoint(IMachinesApi machines) : RpcEndpoint<MachineProbe>
{
    public override string Method => BackendProtocol.MachinesProbe;

    protected override Task<MachineProbe> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.ProbeAsync(parameters.Get<SetupLogin>("login"), cancel);
    }
}
