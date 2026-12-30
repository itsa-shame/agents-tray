using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.scans.scan</c>: <see cref="IMachineScans" />'s ScanAsync.</summary>
internal sealed class MachineScansScanEndpoint(IMachineScans scans) : RpcEndpoint<SessionsSnapshot>
{
    public override string Method => MachineProtocol.ScansScan;

    protected override Task<SessionsSnapshot> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return scans.ScanAsync(parameters.Get<SessionsQuery>("query"), cancel);
    }
}
