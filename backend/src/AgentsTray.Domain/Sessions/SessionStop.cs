namespace AgentsTray.Domain.Sessions;

/// <summary>
///     A running session to stop: its process, checked to be the same one the card showed (its start), and the
///     processes it started.
/// </summary>
public sealed record SessionStop(int Pid, long? ProcStart, DateTimeOffset StartedAt, string? SessionId)
{
    public static SessionStop Of(ActiveSession session)
    {
        return new SessionStop(session.Pid, session.ProcStart, session.StartedAt, session.SessionId);
    }
}
