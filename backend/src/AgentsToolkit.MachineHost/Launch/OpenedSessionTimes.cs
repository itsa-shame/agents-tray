using AgentsToolkit.Core.Services.Launch.Ide;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>The waits of <see cref="OpenedSessions" />.</summary>
public sealed record OpenedSessionTimes
{
    /// <summary>How long the call waits for the prompt before it answers "waiting".</summary>
    public TimeSpan Answer { get; init; } = TimeSpan.FromSeconds(45);

    /// <summary>How long a launch may take until its runner attaches (an IDE's helper is the slowest).</summary>
    public TimeSpan Open { get; init; } = IdeLaunchPasses.PassLifetime;

    /// <summary>How long the prompt is tried again in an open session: the user may have to sign in first.</summary>
    public TimeSpan Try { get; init; } = TimeSpan.FromMinutes(10);

    public TimeSpan BetweenTries { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>The time in which at most <see cref="OpenedSessions.MaxSessions" /> sessions are opened.</summary>
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(10);
}
