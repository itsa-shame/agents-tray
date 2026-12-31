using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Machines.Endpoints;

/// <summary><c>machines.endSession</c>: <see cref="IMachinesApi" />'s EndSessionAsync.</summary>
internal sealed class MachinesEndSessionEndpoint(IMachinesApi machines) : RpcEndpoint
{
    public override string Method => BackendProtocol.MachinesEndSession;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.EndSessionAsync(parameters.Get<string>("session"), cancel);
    }
}
