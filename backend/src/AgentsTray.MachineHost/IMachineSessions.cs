using AgentsTray.Domain.Sessions;

namespace AgentsTray.MachineHost;

/// <summary>What is asked of a machine about one of its sessions.</summary>
public interface IMachineSessions
{
    Task<SessionStopOutcome> StopAsync(SessionStop stop);
}
