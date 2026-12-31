using Traika.Domain.Sessions;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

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
