namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     How long a step's ssh may take, and how often a lost session is tried again: a step is idempotent and a long one
///     runs as a job on the server, so trying again follows the job rather than starting over.
/// </summary>
/// <param name="Timeout">The ssh is killed after this.</param>
/// <param name="Retries">How many times a session lost on the way is tried again.</param>
public sealed record StepLimits(TimeSpan Timeout, int Retries)
{
    /// <summary>A probe, a check: short, never tried again (a wrong password must not count twice).</summary>
    public static readonly StepLimits Probe = new(TimeSpan.FromSeconds(90), 0);

    /// <summary>A root step that writes a few files.</summary>
    public static readonly StepLimits Short = new(TimeSpan.FromMinutes(5), 3);

    /// <summary>The archive: about 40 MB.</summary>
    public static readonly StepLimits Upload = new(TimeSpan.FromMinutes(10), 3);

    /// <summary>A job: packages, an agent's installer, the helper's update or clean.</summary>
    public static readonly StepLimits Job = new(TimeSpan.FromMinutes(30), 3);

    /// <summary>The pause before a lost session is tried again.</summary>
    public static readonly TimeSpan RetryPause = TimeSpan.FromSeconds(5);
}
