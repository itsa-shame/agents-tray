using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineSessions(RpcConnection machine) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return machine.CallAsync<SessionStopOutcome>(MachineProtocol.SessionsStop, RpcArgs.Of("stop", stop));
    }
}
