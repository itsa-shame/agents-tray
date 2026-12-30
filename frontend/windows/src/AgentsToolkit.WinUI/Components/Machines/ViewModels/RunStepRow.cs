using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     A step of a run as its list draws it: its name, its state (a mark: waiting, running, done, skipped, unavailable,
///     failed), a note for a skipped or unavailable one; <see cref="Key" /> names it for the test engine.
/// </summary>
public sealed record RunStepRow(string Key, string Name, StepState? State, string Note, bool IsCurrent)
{
    public bool IsWaiting => State is null;

    public bool IsRunning => State == StepState.Running;

    public bool IsDone => State == StepState.Done;

    public bool IsPassed => State is StepState.Skipped or StepState.Unavailable;

    public bool IsFailed => State == StepState.Failed;

    public bool HasNote => Note.Length > 0;

    /// <summary>"agent:Codex", "packages": the step, and an agent's step its agent.</summary>
    public static string KeyOf(RunStep step)
    {
        var name = char.ToLowerInvariant(step.Step.ToString()[0]) + step.Step.ToString()[1..];
        return step.Agent is { } agent ? $"{name}:{agent}" : name;
    }
}
