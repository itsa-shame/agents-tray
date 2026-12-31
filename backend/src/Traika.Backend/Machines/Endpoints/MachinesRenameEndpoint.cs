using Traika.Domain.Config.Machines;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Machines.Endpoints;

/// <summary><c>machines.rename</c>: <see cref="IMachinesApi" />'s RenameAsync.</summary>
internal sealed class MachinesRenameEndpoint(IMachinesApi machines) : RpcEndpoint<Machine>
{
    public override string Method => BackendProtocol.MachinesRename;

    protected override Task<Machine> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.RenameAsync(parameters.Get<string>("machineId"), parameters.Get<string>("name"), cancel);
    }
}
