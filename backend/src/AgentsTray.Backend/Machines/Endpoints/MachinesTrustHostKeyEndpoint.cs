using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.trustHostKey</c>: <see cref="IMachinesApi" />'s TrustHostKeyAsync.</summary>
internal sealed class MachinesTrustHostKeyEndpoint(IMachinesApi machines) : RpcEndpoint<HostKeyOffer>
{
    public override string Method => BackendProtocol.MachinesTrustHostKey;

    protected override Task<HostKeyOffer> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.TrustHostKeyAsync(parameters.Get<string>("address"), parameters.Get<int>("port"),
            parameters.Get<string>("fingerprint"), cancel);
    }
}
