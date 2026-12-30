using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Core.Instance.Protocol;

/// <summary>A decoded answer: the settings, or none, with the reason when it was not a usable answer.</summary>
/// <param name="Problem">Null when the app answered, and when it does not answer (starting, an earlier version).</param>
public sealed record LaunchAnswer(LaunchSettings? Settings, string? Problem)
{
    public static readonly LaunchAnswer None = new(null, null);

    public static LaunchAnswer Bad(string problem)
    {
        return new LaunchAnswer(null, problem);
    }
}
