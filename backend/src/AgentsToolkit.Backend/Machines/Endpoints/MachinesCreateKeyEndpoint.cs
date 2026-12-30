using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.createKey</c>: <see cref="IMachinesApi" />'s CreateKeyAsync.</summary>
internal sealed class MachinesCreateKeyEndpoint(IMachinesApi machines) : RpcEndpoint<PublicKeyFile>
{
    public override string Method => BackendProtocol.MachinesCreateKey;

    protected override Task<PublicKeyFile> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.CreateKeyAsync(cancel);
    }
}
