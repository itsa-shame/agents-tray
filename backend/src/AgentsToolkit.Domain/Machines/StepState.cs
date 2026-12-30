namespace AgentsToolkit.Domain.Machines;

/// <summary>Where a step of a run is.</summary>
public enum StepState
{
    /// <summary>It runs; <see cref="MachineProgress.Output" /> carries what it printed since the last notification.</summary>
    Running,

    /// <summary>It ended well.</summary>
    Done,

    /// <summary>There was nothing to do.</summary>
    Skipped,

    /// <summary>The server cannot have it (linger without systemd); the run goes on.</summary>
    Unavailable,

    /// <summary>It failed; <see cref="MachineProgress.Failure" /> says why, and the run ends.</summary>
    Failed
}
