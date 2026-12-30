using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary><c>machines.cancel</c>: <see cref="IMachinesApi" />'s CancelAsync.</summary>
internal sealed class MachinesCancelEndpoint(IMachinesApi machines) : RpcEndpoint<bool>
{
    public override string Method => BackendProtocol.MachinesCancel;

    protected override Task<bool> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.CancelAsync(parameters.Get<string>("run"), cancel);
    }
}
