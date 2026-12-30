namespace AgentsToolkit.Domain.Sessions;

/// <summary>What stopping a session did.</summary>
public abstract record SessionStopOutcome
{
    /// <summary>The session's process is gone already, or another process has its id now: nothing was ended.</summary>
    public sealed record NotRunning : SessionStopOutcome;

    /// <summary>The session's process ended, and <paramref name="Ended" /> of the <paramref name="Started" /> processes it started.</summary>
    public sealed record Stopped(int Ended, int Started) : SessionStopOutcome;

    /// <summary>The session's process could not be ended.</summary>
    public sealed record Failed(string Error) : SessionStopOutcome;
}
