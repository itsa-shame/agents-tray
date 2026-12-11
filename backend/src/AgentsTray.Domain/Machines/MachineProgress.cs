using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Machines;

/// <summary>A step of a run as it goes (<c>machines.progress</c>): the clients' progress list.</summary>
/// <param name="Run">The run's id, as the client chose it.</param>
public sealed record MachineProgress(string Run, SetupStep Step, StepState State)
{
    /// <summary>The agent of an <see cref="SetupStep.Agent" /> step.</summary>
    public AgentKind? Agent { get; init; }

    /// <summary>Lines the step printed since its last notification (raw, scrubbed of the password); null for none.</summary>
    public string? Output { get; init; }

    /// <summary>Why the step failed (<see cref="StepState.Failed" />).</summary>
    public SetupFailure? Failure { get; init; }
}
