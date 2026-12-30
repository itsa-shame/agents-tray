using System.Collections.Immutable;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>
///     One step of a setup, an update or a clean as the run's list shows it: planned (no state yet), then as
///     <c>machines.progress</c> reported it, with the lines it printed (the last <see cref="MaxLines" />).
/// </summary>
public sealed record RunStep(SetupStep Step, AgentKind? Agent)
{
    /// <summary>The output kept per step: enough for apt's and an installer's last screen.</summary>
    public const int MaxLines = 400;

    /// <summary>Null while the step has not started.</summary>
    public StepState? State { get; init; }

    public ImmutableList<string> Output { get; init; } = [];

    public SetupFailure? Failure { get; init; }

    public bool IsStep(SetupStep step, AgentKind? agent)
    {
        return Step == step && (step != SetupStep.Agent || Agent == agent);
    }

    /// <summary>This step with a progress report applied: its state, a line added, its failure.</summary>
    public RunStep With(MachineProgress progress)
    {
        var output = progress.Output is { Length: > 0 } line ? Output.Add(line) : Output;
        if (output.Count > MaxLines) output = output.RemoveRange(0, output.Count - MaxLines);

        return this with { State = progress.State, Output = output, Failure = progress.Failure ?? Failure };
    }
}
