namespace AgentsToolkit.Domain.Sessions;

public enum SessionStatus
{
    Unknown,
    Busy,
    Idle,

    /// <summary>The agent waits for the user to approve a tool call.</summary>
    Waiting
}