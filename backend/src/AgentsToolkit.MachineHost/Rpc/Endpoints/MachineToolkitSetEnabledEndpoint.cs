using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.setEnabled</c>: <see cref="IMachineToolkit" />'s SetEnabledAsync.</summary>
internal sealed class MachineToolkitSetEnabledEndpoint(IMachineToolkit toolkit) : RpcEndpoint
{
    public override string Method => MachineProtocol.ToolkitSetEnabled;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.SetEnabledAsync(parameters.Get<bool>("enabled"), cancel);
    }
}
