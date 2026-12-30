"""A run's steps (the Windows client's RunViewModelTests.cs): the plans, reports filling their steps, the kept lines,
the run's own reports only, a failure named by its step, skipped and unavailable steps."""

from __future__ import annotations

import dataclasses

from agents_toolkit.presentation.machines import run_steps
from agents_toolkit.presentation.machines.models import RunStep
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    Language,
    MachineProgress,
    SetupFailure,
    SetupFailureReason,
    SetupStep,
    StepState,
)

EN = texts_for(Language.EN)


def report(step: SetupStep, state: StepState, run: str = "r", **changes: object) -> MachineProgress:
    return dataclasses.replace(MachineProgress(run=run, step=step, state=state), **changes)


def test_a_setup_plans_each_step_and_an_agent_step_per_agent_in_order() -> None:
    steps = run_steps.set_up((AgentKind.CLAUDE, AgentKind.CODEX))

    assert [step.step for step in steps] == [
        SetupStep.PREPARE,
        SetupStep.PACKAGES,
        SetupStep.SERVICE_USER,
        SetupStep.LINGER,
        SetupStep.HELPER,
        SetupStep.UPLOAD,
        SetupStep.AGENT,
        SetupStep.AGENT,
        SetupStep.RECORD,
        SetupStep.VERIFY,
    ]
    assert [step.agent for step in steps if step.agent is not None] == [AgentKind.CLAUDE, AgentKind.CODEX]
    assert [step.step for step in run_steps.update()] == [
        SetupStep.PROBE,
        SetupStep.UPLOAD,
        SetupStep.RECORD,
        SetupStep.VERIFY,
    ]
    assert [step.step for step in run_steps.clean()] == [SetupStep.CLEAN, SetupStep.CONFIRM]


def test_reports_fill_their_step_an_agent_s_its_agent_and_an_unplanned_one_goes_last() -> None:
    steps = run_steps.set_up((AgentKind.CLAUDE, AgentKind.CODEX))

    steps = run_steps.apply(steps, report(SetupStep.AGENT, StepState.DONE, agent=AgentKind.CODEX))
    steps = run_steps.apply(steps, report(SetupStep.PACKAGES, StepState.RUNNING, output="Get:1"))
    steps = run_steps.apply(steps, report(SetupStep.CONFIRM, StepState.DONE))

    assert next(step for step in steps if step.agent is AgentKind.CODEX).state is StepState.DONE
    assert next(step for step in steps if step.agent is AgentKind.CLAUDE).state is None
    assert next(step for step in steps if step.step is SetupStep.PACKAGES).output == ("Get:1",)
    assert steps[-1].step is SetupStep.CONFIRM
    current = run_steps.current(steps)
    assert current is not None
    assert current.step is SetupStep.PACKAGES


def test_a_step_keeps_its_last_lines_only() -> None:
    step = RunStep(SetupStep.PACKAGES, None)
    for i in range(RunStep.MAX_LINES + 5):
        step = step.with_progress(report(SetupStep.PACKAGES, StepState.RUNNING, output=f"line {i}"))

    assert len(step.output) == RunStep.MAX_LINES
    assert step.output[0] == "line 5"


def test_the_list_follows_its_own_run_only_and_shows_the_running_step_s_output() -> None:
    run = RunViewModel(EN)
    run.start("add-1", run_steps.clean())

    run.apply(report(SetupStep.CLEAN, StepState.DONE, run="other"))
    run.apply(report(SetupStep.CLEAN, StepState.RUNNING, run="add-1", output="stopping sessions"))

    assert run.is_running
    assert run.rows[0].is_running
    assert run.rows[0].is_current
    assert run.rows[1].is_waiting
    assert run.output == "stopping sessions"
    assert run.rows[0].key == "clean"


def test_a_failure_names_its_step_says_what_to_do_and_keeps_the_raw_detail_apart() -> None:
    run = RunViewModel(EN)
    run.start("add-1", run_steps.set_up((AgentKind.CLAUDE,)))
    failure = SetupFailure(
        reason=SetupFailureReason.STEP_FAILED, detail="E: Hash Sum mismatch\n", step=SetupStep.PACKAGES
    )
    run.apply(report(SetupStep.PACKAGES, StepState.FAILED, run="add-1", failure=failure))

    run.end(failure)

    assert not run.is_running
    assert run.failure_title == "Stopped at “Packages”:"
    assert run.failure_text == EN.failure_text(SetupFailureReason.STEP_FAILED)
    assert run.failure_detail == "E: Hash Sum mismatch"
    assert run.failure_reason is SetupFailureReason.STEP_FAILED
    assert next(row for row in run.rows if row.key == "packages").is_failed


def test_skipped_and_unavailable_steps_say_so() -> None:
    run = RunViewModel(EN)
    run.start("add-1", run_steps.set_up(()))
    run.apply(report(SetupStep.LINGER, StepState.UNAVAILABLE, run="add-1"))
    run.apply(report(SetupStep.PACKAGES, StepState.SKIPPED, run="add-1"))

    linger = next(row for row in run.rows if row.key == "linger")
    assert linger.note == "not available on this server"
    assert next(row for row in run.rows if row.key == "packages").note == "nothing to do"
    assert linger.is_passed


def test_an_agent_s_step_is_keyed_by_the_agent_s_name_and_the_output_toggles() -> None:
    run = RunViewModel(EN)
    run.start("add-1", run_steps.set_up((AgentKind.CODEX,)))

    assert [row.key for row in run.rows if row.key.startswith("agent")] == ["agent:Codex"]
    assert next(row.key for row in run.rows if row.name == EN.step_name(SetupStep.SERVICE_USER, None)) == "serviceUser"
    assert run.output_toggle_text == EN.show_output
    run.toggle_output()
    assert run.output_shown
    assert run.output_toggle_text == EN.hide_output
