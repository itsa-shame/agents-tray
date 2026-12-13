using AgentsTray.Backend.Machines;
using AgentsTray.MachineHost;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Backend.Sessions;

/// <summary>A server's session is stopped there, by its part: by the session's runner, else its process tree.</summary>
internal sealed class ServerMachineSessions(ServerMachineHost server) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return server.AskAsync((machine, _) => machine.Sessions.StopAsync(ServerStamps.Unstamp(stop)));
    }
}
