using Traika.Domain.Sessions;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Remote;

internal sealed class RemoteMachineSessions(RpcConnection machine) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return machine.CallAsync<SessionStopOutcome>(MachineProtocol.SessionsStop, RpcArgs.Of("stop", stop));
    }
}
