namespace AgentsToolkit.Domain.Launch;

/// <summary>How a launch the clients wait on came out (<see cref="LaunchSettled" />).</summary>
public enum LaunchSettlement
{
    /// <summary>The agent's runner attached: the agent opened in its terminal or IDE.</summary>
    Opened,

    /// <summary>The IDE launch was withdrawn: no helper picked it up, or the helper refused or failed it.</summary>
    Dropped,

    /// <summary>No runner attached in time; the agent may still open later.</summary>
    TimedOut
}

/// <summary>
///     A launch answered as started has come out (<c>launch.settled</c>): its agent opened, its IDE launch was dropped,
///     or its time is up. The clients stop waiting on it (the "New agent" button's busy look).
/// </summary>
/// <param name="Launch">The launch's id, as <see cref="LaunchOutcome.Started.LaunchId" /> gave it.</param>
public sealed record LaunchSettled(string Launch, LaunchSettlement Settlement);
