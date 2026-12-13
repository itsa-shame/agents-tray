using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.publicKeys</c>: <see cref="IMachinesApi" />'s PublicKeysAsync.</summary>
internal sealed class MachinesPublicKeysEndpoint(IMachinesApi machines) : RpcEndpoint<IReadOnlyList<PublicKeyFile>>
{
    public override string Method => BackendProtocol.MachinesPublicKeys;

    protected override Task<IReadOnlyList<PublicKeyFile>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.PublicKeysAsync(cancel);
    }
}
