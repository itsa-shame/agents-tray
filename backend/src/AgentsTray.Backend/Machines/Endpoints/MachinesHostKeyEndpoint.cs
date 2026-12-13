using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.hostKey</c>: <see cref="IMachinesApi" />'s HostKeyAsync.</summary>
internal sealed class MachinesHostKeyEndpoint(IMachinesApi machines) : RpcEndpoint<HostKeyOffer>
{
    public override string Method => BackendProtocol.MachinesHostKey;

    protected override Task<HostKeyOffer> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.HostKeyAsync(parameters.Get<string>("address"), parameters.Get<int>("port"), cancel);
    }
}
