"""The steps a run will report, in the order it runs them (docs/protocol/types.md, SetupStep; the Windows client's
Components/Machines/Helpers/RunSteps.cs), and the list as the reports come: a setup prepares, adds packages, the
agents' account, linger, the helper, uploads the server part, installs each chosen agent, records and checks; an update
looks, uploads, records, checks; a clean cleans and confirms. A step reported that the plan lacks is added at the end,
so nothing reported is lost."""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.presentation.machines.models import RunStep
from agents_toolkit.protocol.models import AgentKind, MachineProgress, SetupStep, StepState


def set_up(agents: Sequence[AgentKind]) -> tuple[RunStep, ...]:
    return (
        RunStep(SetupStep.PREPARE, None),
        RunStep(SetupStep.PACKAGES, None),
        RunStep(SetupStep.SERVICE_USER, None),
        RunStep(SetupStep.LINGER, None),
        RunStep(SetupStep.HELPER, None),
        RunStep(SetupStep.UPLOAD, None),
        *(RunStep(SetupStep.AGENT, agent) for agent in agents),
        RunStep(SetupStep.RECORD, None),
        RunStep(SetupStep.VERIFY, None),
    )


def update() -> tuple[RunStep, ...]:
    return (
        RunStep(SetupStep.PROBE, None),
        RunStep(SetupStep.UPLOAD, None),
        RunStep(SetupStep.RECORD, None),
        RunStep(SetupStep.VERIFY, None),
    )


def clean() -> tuple[RunStep, ...]:
    return (RunStep(SetupStep.CLEAN, None), RunStep(SetupStep.CONFIRM, None))


def apply(steps: tuple[RunStep, ...], progress: MachineProgress) -> tuple[RunStep, ...]:
    """The list with one report applied to its step (added last when the plan has none)."""
    index = next((i for i, step in enumerate(steps) if step.is_step(progress.step, progress.agent)), None)
    if index is None:
        return (*steps, RunStep(progress.step, progress.agent).with_progress(progress))
    return (*steps[:index], steps[index].with_progress(progress), *steps[index + 1 :])


def current(steps: Sequence[RunStep]) -> RunStep | None:
    """The step that is running now, else the last one that reported, else the first."""
    running = [step for step in steps if step.state == StepState.RUNNING]
    if running:
        return running[-1]
    reported = [step for step in steps if step.state is not None]
    if reported:
        return reported[-1]
    return steps[0] if steps else None


def failed(steps: Sequence[RunStep]) -> RunStep | None:
    """The step that failed, if one did."""
    return next((step for step in steps if step.state == StepState.FAILED), None)
