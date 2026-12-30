namespace AgentsToolkit.Domain.Sessions;

/// <summary>
///     A running session to stop: its machine and process, checked to be the same one the card showed (its start), and
///     the processes it started.
/// </summary>
public sealed record SessionStop(int Pid, long? ProcStart, DateTimeOffset StartedAt, string? SessionId)
{
    /// <summary>The machine the session runs on; null = this computer.</summary>
    public string? MachineId { get; init; }

    public static SessionStop Of(ActiveSession session)
    {
        return new SessionStop(session.Pid, session.ProcStart, session.StartedAt, session.SessionId)
            { MachineId = session.MachineId };
    }
}
