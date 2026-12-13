using AgentsTray.MachineHost.Errors;
using AgentsTray.MachineHost.Sessions;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.MachineHost.Local;

/// <summary>This computer's sessions: a stop asks the session's runner, else ends its process tree, off the caller's thread.</summary>
public sealed class LocalMachineSessions(SessionStopper stopper) : IMachineSessions
{
    public Task<SessionStopOutcome> StopAsync(SessionStop stop)
    {
        return BackendErrors.RunAsync(() => Task.Run(() => stopper.StopAsync(stop)));
    }
}
