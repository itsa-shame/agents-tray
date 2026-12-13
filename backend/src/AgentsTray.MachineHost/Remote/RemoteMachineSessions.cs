using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Remote;

internal sealed class RemoteMachineSessions(RpcConnection machine) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return machine.CallAsync<SessionStopOutcome>(MachineProtocol.SessionsStop, RpcArgs.Of("stop", stop));
    }
}
