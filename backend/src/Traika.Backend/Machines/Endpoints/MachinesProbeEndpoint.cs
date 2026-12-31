using Traika.Domain.Machines;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Machines.Endpoints;

/// <summary><c>machines.probe</c>: <see cref="IMachinesApi" />'s ProbeAsync.</summary>
internal sealed class MachinesProbeEndpoint(IMachinesApi machines) : RpcEndpoint<MachineProbe>
{
    public override string Method => BackendProtocol.MachinesProbe;

    protected override Task<MachineProbe> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.ProbeAsync(parameters.Get<SetupLogin>("login"), cancel);
    }
}
