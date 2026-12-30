using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Machines;

/// <summary>How a setup, an update or a clean ended.</summary>
public sealed record MachineRunOutcome
{
    /// <summary>The machine as stored now (setup, update); null after a clean and when the run failed.</summary>
    public Machine? Machine { get; init; }

    /// <summary>Why the run failed; null when it ended well.</summary>
    public SetupFailure? Failure { get; init; }

    /// <summary>Packages the install had added that a clean kept, because something else came to need them.</summary>
    public IReadOnlyList<string> KeptPackages { get; init; } = [];

    public bool Succeeded => Failure is null;

    public static MachineRunOutcome Failed(SetupFailure failure)
    {
        return new MachineRunOutcome { Failure = failure };
    }
}
