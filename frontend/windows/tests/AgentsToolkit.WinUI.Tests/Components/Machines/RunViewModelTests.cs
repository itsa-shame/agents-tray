using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class RunViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    [Fact]
    public void A_setup_plans_each_step_and_an_agent_step_per_agent_in_order()
    {
        var steps = RunSteps.SetUp([AgentKind.Claude, AgentKind.Codex]);

        Assert.Equal(
        [
            SetupStep.Prepare, SetupStep.Packages, SetupStep.ServiceUser, SetupStep.Linger, SetupStep.Helper,
            SetupStep.Upload, SetupStep.Agent, SetupStep.Agent, SetupStep.Record, SetupStep.Verify
        ], steps.Select(step => step.Step));
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], steps.Where(step => step.Agent is not null).Select(s => s.Agent!.Value));
        Assert.Equal([SetupStep.Probe, SetupStep.Upload, SetupStep.Record, SetupStep.Verify],
            RunSteps.Update().Select(step => step.Step));
        Assert.Equal([SetupStep.Clean, SetupStep.Confirm], RunSteps.Clean().Select(step => step.Step));
    }

    [Fact]
    public void Reports_fill_their_step_an_agent_s_its_agent_and_an_unplanned_one_goes_last()
    {
        var steps = RunSteps.SetUp([AgentKind.Claude, AgentKind.Codex]);

        steps = RunSteps.Apply(steps, new MachineProgress("r", SetupStep.Agent, StepState.Done) { Agent = AgentKind.Codex });
        steps = RunSteps.Apply(steps, new MachineProgress("r", SetupStep.Packages, StepState.Running) { Output = "Get:1" });
        steps = RunSteps.Apply(steps, new MachineProgress("r", SetupStep.Confirm, StepState.Done));

        Assert.Equal(StepState.Done, steps.Single(step => step.Agent == AgentKind.Codex).State);
        Assert.Null(steps.Single(step => step.Agent == AgentKind.Claude).State);
        Assert.Equal(["Get:1"], steps.Single(step => step.Step == SetupStep.Packages).Output);
        Assert.Equal(SetupStep.Confirm, steps[^1].Step);
        Assert.Equal(SetupStep.Packages, RunSteps.Current(steps)!.Step);
    }

    [Fact]
    public void A_step_keeps_its_last_lines_only()
    {
        var step = new RunStep(SetupStep.Packages, null);
        for (var i = 0; i < RunStep.MaxLines + 5; i++)
            step = step.With(new MachineProgress("r", SetupStep.Packages, StepState.Running) { Output = $"line {i}" });

        Assert.Equal(RunStep.MaxLines, step.Output.Count);
        Assert.Equal("line 5", step.Output[0]);
    }

    [Fact]
    public void The_list_follows_its_own_run_only_and_shows_the_running_step_s_output()
    {
        var run = new RunViewModel(En);
        run.Start("add-1", RunSteps.Clean());

        run.Apply(new MachineProgress("other", SetupStep.Clean, StepState.Done));
        run.Apply(new MachineProgress("add-1", SetupStep.Clean, StepState.Running) { Output = "stopping sessions" });

        Assert.True(run.IsRunning);
        Assert.True(run.Rows[0].IsRunning);
        Assert.True(run.Rows[0].IsCurrent);
        Assert.True(run.Rows[1].IsWaiting);
        Assert.Equal("stopping sessions", run.Output);
        Assert.Equal("clean", run.Rows[0].Key);
    }

    [Fact]
    public void A_failure_names_its_step_says_what_to_do_and_keeps_the_raw_detail_apart()
    {
        var run = new RunViewModel(En);
        run.Start("add-1", RunSteps.SetUp([AgentKind.Claude]));
        var failure = new SetupFailure(SetupFailureReason.StepFailed, "E: Hash Sum mismatch\n") { Step = SetupStep.Packages };
        run.Apply(new MachineProgress("add-1", SetupStep.Packages, StepState.Failed) { Failure = failure });

        run.End(failure);

        Assert.False(run.IsRunning);
        Assert.Equal("Stopped at “Packages”:", run.FailureTitle);
        Assert.Equal(En.FailStepFailed, run.FailureText);
        Assert.Equal("E: Hash Sum mismatch", run.FailureDetail);
        Assert.Equal(SetupFailureReason.StepFailed, run.FailureReason);
        Assert.True(run.Rows.Single(row => row.Key == "packages").IsFailed);
    }

    [Fact]
    public void Skipped_and_unavailable_steps_say_so()
    {
        var run = new RunViewModel(En);
        run.Start("add-1", RunSteps.SetUp([]));
        run.Apply(new MachineProgress("add-1", SetupStep.Linger, StepState.Unavailable));
        run.Apply(new MachineProgress("add-1", SetupStep.Packages, StepState.Skipped));

        Assert.Equal("not available on this server", run.Rows.Single(row => row.Key == "linger").Note);
        Assert.Equal("nothing to do", run.Rows.Single(row => row.Key == "packages").Note);
        Assert.True(run.Rows.Single(row => row.Key == "linger").IsPassed);
    }

    [Fact]
    public void The_copy_buttons_tooltips_follow_the_language()
    {
        var run = new RunViewModel(En);
        var raised = new List<string?>();
        run.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        run.ShowTexts(Texts.For(Language.Ru));

        Assert.Equal("Скопировать вывод", run.CopyOutputTip);
        Assert.Equal("Скопировать ошибку", run.CopyErrorTip);
        Assert.Contains(nameof(RunViewModel.CopyOutputTip), raised);
        Assert.Contains(nameof(RunViewModel.CopyErrorTip), raised);
    }
}
