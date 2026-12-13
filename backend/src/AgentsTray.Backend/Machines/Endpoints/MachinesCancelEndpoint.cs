using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Machines.Endpoints;

/// <summary><c>machines.cancel</c>: <see cref="IMachinesApi" />'s CancelAsync.</summary>
internal sealed class MachinesCancelEndpoint(IMachinesApi machines) : RpcEndpoint<bool>
{
    public override string Method => BackendProtocol.MachinesCancel;

    protected override Task<bool> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return machines.CancelAsync(parameters.Get<string>("run"), cancel);
    }
}
