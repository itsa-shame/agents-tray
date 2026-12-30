using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.publicKeys</c>: <see cref="IMachinesApi" />'s PublicKeysAsync.</summary>
internal sealed class MachinesPublicKeysEndpoint(IMachinesApi machines) : RpcEndpoint<IReadOnlyList<PublicKeyFile>>
{
    public override string Method => BackendProtocol.MachinesPublicKeys;

    protected override Task<IReadOnlyList<PublicKeyFile>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.PublicKeysAsync(cancel);
    }
}
