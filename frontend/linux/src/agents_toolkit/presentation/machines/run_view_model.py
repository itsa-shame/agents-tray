"""A setup's, an update's or a clean's run as a list of steps (the Windows client's
Components/Machines/ViewModels/RunViewModel.cs and its RunStepsView): planned when it starts, each step's state and
output from `machines.progress` reports of its run id, its output under the list (collapsible; the running step's, else
the failed one's), and the way it ended: the failure worded with what to do and its raw detail. The screen that owns it
starts the call and gives it the outcome.

What a view watches (each raised through `changed(name)`): rows (RunStepRow: key, name, state, note, is_current and the
is_* marks), is_running, has_started, is_cancelling, can_cancel, output, has_output, output_shown,
output_toggle_text, failure_title, has_failure, failure_text, failure_detail, has_failure_detail. Read when needed:
id, failure_reason. Its control: toggle_output() (Show / Hide output). The owner calls start(id, planned),
apply(progress) (connected to the actions' `progress`), cancelling(), cancel_refused(), end(failure), reset(),
show_texts(texts). A view that follows every change uses watch_all.
"""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.presentation.machines import run_steps
from agents_toolkit.presentation.machines.models import RunStep, RunStepRow
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MachineProgress, SetupFailure, SetupFailureReason, StepState


class RunViewModel(NotifyingModel):
    _rows: tuple[RunStepRow, ...] = ()
    _is_running: bool = False
    _is_cancelling: bool = False
    _output: str = ""
    _output_shown: bool = False
    _failure_title: str | None = None
    _failure_text: str = ""
    _failure_detail: str = ""

    def __init__(self, texts: Texts) -> None:
        super().__init__()
        self._texts = texts
        self._id: str | None = None
        self._steps: tuple[RunStep, ...] = ()
        self._failure_reason: SetupFailureReason | None = None

    @property
    def rows(self) -> tuple[RunStepRow, ...]:
        return self._rows

    @property
    def is_running(self) -> bool:
        """The run's call has not answered yet."""
        return self._is_running

    @property
    def id(self) -> str | None:
        """The run's id while it runs or after it ended; None before it started."""
        return self._id

    @property
    def has_started(self) -> bool:
        return self._id is not None

    @property
    def is_cancelling(self) -> bool:
        """Cancel was asked and the run has not ended yet."""
        return self._is_cancelling

    @property
    def can_cancel(self) -> bool:
        return self._is_running and not self._is_cancelling

    @property
    def output(self) -> str:
        """The lines of the step the output follows: the running one, else the failed one, else the last."""
        return self._output

    @property
    def has_output(self) -> bool:
        return len(self._output) > 0

    @property
    def output_shown(self) -> bool:
        return self._output_shown

    @property
    def output_toggle_text(self) -> str:
        return self._texts.hide_output if self._output_shown else self._texts.show_output

    @property
    def copy_output_tip(self) -> str:
        return self._texts.copy_output

    @property
    def copy_error_tip(self) -> str:
        return self._texts.copy_error

    @property
    def failure_title(self) -> str | None:
        """ "Stopped at “Packages”:" (or the reason worded when no step is named); None while nothing failed."""
        return self._failure_title

    @property
    def has_failure(self) -> bool:
        return self._failure_title is not None

    @property
    def failure_text(self) -> str:
        return self._failure_text

    @property
    def failure_detail(self) -> str:
        """The raw text behind the failure (ssh's or the step's last lines); never prose."""
        return self._failure_detail

    @property
    def has_failure_detail(self) -> bool:
        return len(self._failure_detail) > 0

    @property
    def failure_reason(self) -> SetupFailureReason | None:
        """The reason of the failure the run ended with; None when it did not fail."""
        return self._failure_reason

    def toggle_output(self) -> None:
        if self._set("output_shown", not self._output_shown):
            self.changed("output_toggle_text")

    def start(self, run_id: str, planned: Sequence[RunStep]) -> None:
        """A new run starts: its id (its reports carry it) and the steps it will report."""
        self._id = run_id
        self._steps = tuple(planned)
        self._set_running(True)
        self._set_cancelling(False)
        self._failure_reason = None
        self._show_failure(None)
        self._show()
        self.changed("has_started")

    def apply(self, progress: MachineProgress) -> None:
        """A report of some run: this run's are applied, others' ignored."""
        if progress.run != self._id:
            return
        self._steps = run_steps.apply(self._steps, progress)
        self._show()

    def cancelling(self) -> None:
        if self._is_running:
            self._set_cancelling(True)

    def cancel_refused(self) -> None:
        """The cancel did not reach the run (it ended meanwhile, or the backend could not be asked)."""
        self._set_cancelling(False)

    def end(self, failure: SetupFailure | None) -> None:
        """The run's call answered: it ended well, or why it failed (also a failure the backend raised)."""
        self._set_running(False)
        self._set_cancelling(False)
        self._failure_reason = failure.reason if failure is not None else None
        self._show_failure(failure)
        self._show()

    def reset(self) -> None:
        """Forgets the run (a new one is about to start, or the screen goes back)."""
        self._id = None
        self._steps = ()
        self._set_running(False)
        self._set_cancelling(False)
        self._failure_reason = None
        self._show_failure(None)
        self._show()
        self.changed("has_started")

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        self.changed("output_toggle_text", "copy_output_tip", "copy_error_tip")
        self._show()

    def _set_running(self, value: bool) -> None:
        if self._set("is_running", value):
            self.changed("can_cancel")

    def _set_cancelling(self, value: bool) -> None:
        if self._set("is_cancelling", value):
            self.changed("can_cancel")

    def _show_failure(self, failure: SetupFailure | None) -> None:
        if failure is None:
            title: str | None = None
            text = detail = ""
        else:
            step = self._failed_step(failure)
            reason = self._texts.failure_text(failure.reason)
            if step is None:
                title, text = reason, ""
            else:
                name = self._texts.step_name(step.step, step.agent)
                title, text = self._texts.format_with(self._texts.run_stopped, name), reason
            detail = failure.detail.strip()
        if self._set("failure_title", title):
            self.changed("has_failure")
        self._set("failure_text", text)
        if self._set("failure_detail", detail):
            self.changed("has_failure_detail")

    def _failed_step(self, failure: SetupFailure) -> RunStep | None:
        """The step the failure names (its failed one in the list, else the step alone), else the list's failed one."""
        if failure.step is None:
            return run_steps.failed(self._steps)
        listed = next(
            (s for s in self._steps if s.step == failure.step and s.state == StepState.FAILED),
            None,
        )
        return listed if listed is not None else RunStep(failure.step, None)

    def _show(self) -> None:
        current = run_steps.current(self._steps) if self._is_running else None
        rows = tuple(
            RunStepRow(
                RunStepRow.key_of(step),
                self._texts.step_name(step.step, step.agent),
                step.state,
                self._note(step.state),
                step is current,
            )
            for step in self._steps
        )
        self._set("rows", rows)
        shown = run_steps.failed(self._steps) or current or next((s for s in reversed(self._steps) if s.output), None)
        if self._set("output", "" if shown is None else "\n".join(shown.output)):
            self.changed("has_output")

    def _note(self, state: StepState | None) -> str:
        if state == StepState.SKIPPED:
            return self._texts.step_skipped
        if state == StepState.UNAVAILABLE:
            return self._texts.step_unavailable
        return ""
