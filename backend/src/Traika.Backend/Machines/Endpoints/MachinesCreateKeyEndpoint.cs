using Traika.Domain.Machines;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Machines.Endpoints;

/// <summary><c>machines.createKey</c>: <see cref="IMachinesApi" />'s CreateKeyAsync.</summary>
internal sealed class MachinesCreateKeyEndpoint(IMachinesApi machines) : RpcEndpoint<PublicKeyFile>
{
    public override string Method => BackendProtocol.MachinesCreateKey;

    protected override Task<PublicKeyFile> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.CreateKeyAsync(cancel);
    }
}
