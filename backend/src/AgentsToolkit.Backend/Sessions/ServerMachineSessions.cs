using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Sessions;

/// <summary>A server's session is stopped there, by its part: by the session's runner, else its process tree.</summary>
internal sealed class ServerMachineSessions(ServerMachineHost server) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return server.AskAsync((machine, _) => machine.Sessions.StopAsync(ServerStamps.Unstamp(stop)));
    }
}
