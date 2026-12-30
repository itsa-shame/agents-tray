using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.MachineHost;

/// <summary>What is asked of a machine about one of its sessions.</summary>
public interface IMachineSessions
{
    Task<SessionStopOutcome> StopAsync(SessionStop stop);
}
