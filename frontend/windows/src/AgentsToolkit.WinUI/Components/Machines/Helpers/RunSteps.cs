using System.Collections.Immutable;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.Helpers;

/// <summary>
///     The steps a run will report, in the order it runs them (docs/protocol/types.md, SetupStep), and the list as the
///     reports come: a setup prepares, adds packages, the agents' account, linger, the helper, uploads the server part,
///     installs each chosen agent, records and checks; an update looks, uploads, records, checks; a clean cleans and
///     confirms. A step reported that the plan lacks is added at the end, so nothing reported is lost.
/// </summary>
public static class RunSteps
{
    public static ImmutableList<RunStep> SetUp(IReadOnlyList<AgentKind> agents)
    {
        return
        [
            new RunStep(SetupStep.Prepare, null), new RunStep(SetupStep.Packages, null),
            new RunStep(SetupStep.ServiceUser, null), new RunStep(SetupStep.Linger, null),
            new RunStep(SetupStep.Helper, null), new RunStep(SetupStep.Upload, null),
            .. agents.Select(agent => new RunStep(SetupStep.Agent, agent)),
            new RunStep(SetupStep.Record, null), new RunStep(SetupStep.Verify, null)
        ];
    }

    public static ImmutableList<RunStep> Update()
    {
        return
        [
            new RunStep(SetupStep.Probe, null), new RunStep(SetupStep.Upload, null),
            new RunStep(SetupStep.Record, null), new RunStep(SetupStep.Verify, null)
        ];
    }

    public static ImmutableList<RunStep> Clean()
    {
        return [new RunStep(SetupStep.Clean, null), new RunStep(SetupStep.Confirm, null)];
    }

    /// <summary>The list with one report applied to its step (added last when the plan has none).</summary>
    public static ImmutableList<RunStep> Apply(ImmutableList<RunStep> steps, MachineProgress progress)
    {
        var index = steps.FindIndex(step => step.IsStep(progress.Step, progress.Agent));
        return index < 0
            ? steps.Add(new RunStep(progress.Step, progress.Agent).With(progress))
            : steps.SetItem(index, steps[index].With(progress));
    }

    /// <summary>The step that is running now, else the last one that reported, else the first.</summary>
    public static RunStep? Current(IReadOnlyList<RunStep> steps)
    {
        return steps.LastOrDefault(step => step.State == StepState.Running)
               ?? steps.LastOrDefault(step => step.State is not null)
               ?? steps.FirstOrDefault();
    }

    /// <summary>The step that failed, if one did.</summary>
    public static RunStep? Failed(IReadOnlyList<RunStep> steps)
    {
        return steps.FirstOrDefault(step => step.State == StepState.Failed);
    }
}
