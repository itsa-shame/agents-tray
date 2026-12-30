namespace AgentsToolkit.Domain.Launch;

/// <summary>Where a headless run stands (<see cref="HeadlessRun" />).</summary>
public enum HeadlessState
{
    Running,

    /// <summary>The agent answered.</summary>
    Done,

    /// <summary>The agent ended without an answer; the run's error says why.</summary>
    Failed,

    /// <summary>Stopped on request.</summary>
    Stopped,

    /// <summary>Stopped because its time was up.</summary>
    TimedOut
}
