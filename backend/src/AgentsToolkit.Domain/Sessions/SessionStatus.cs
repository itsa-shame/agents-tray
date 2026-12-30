namespace AgentsToolkit.Domain.Sessions;

public enum SessionStatus
{
    Unknown,
    Busy,
    Idle,

    /// <summary>The agent waits for the user: it asked a question or for the approval of a tool call.</summary>
    Waiting
}