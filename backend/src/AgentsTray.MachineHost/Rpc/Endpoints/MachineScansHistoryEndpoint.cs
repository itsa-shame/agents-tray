using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.scans.history</c>: <see cref="IMachineScans" />'s HistoryAsync.</summary>
internal sealed class MachineScansHistoryEndpoint(IMachineScans scans) : RpcEndpoint<IReadOnlyList<RecentSession>>
{
    public override string Method => MachineProtocol.ScansHistory;

    protected override Task<IReadOnlyList<RecentSession>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return scans.HistoryAsync(parameters.Optional<List<string>>("excludeIds") ?? [], parameters.Get<int>("max"),
            cancel);
    }
}
