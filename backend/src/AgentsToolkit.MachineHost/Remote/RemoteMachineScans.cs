using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineScans(RpcConnection machine) : IMachineScans
{
    public Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel)
    {
        return machine.CallAsync<SessionsSnapshot>(MachineProtocol.ScansScan, RpcArgs.Of("query", query), cancel);
    }

    public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
        CancellationToken cancel)
    {
        return machine.CallAsync<IReadOnlyList<RecentSession>>(MachineProtocol.ScansHistory,
            RpcArgs.Of("excludeIds", excludeIds, "max", max), cancel);
    }
}
