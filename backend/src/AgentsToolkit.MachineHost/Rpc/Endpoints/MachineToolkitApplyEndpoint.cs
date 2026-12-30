using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.apply</c>: <see cref="IMachineToolkit" />'s ApplyAsync.</summary>
internal sealed class MachineToolkitApplyEndpoint(IMachineToolkit toolkit) : RpcEndpoint<IReadOnlyList<ToolkitOutcomeData>>
{
    public override string Method => MachineProtocol.ToolkitApply;

    protected override Task<IReadOnlyList<ToolkitOutcomeData>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.ApplyAsync(parameters.Get<string>("accountId"), parameters.Get<List<ToolkitWriteData>>("writes"),
            parameters.Get<List<string>>("removes"), parameters.Optional<List<string>>("own") ?? [],
            parameters.Get<string>("label"), cancel);
    }
}
