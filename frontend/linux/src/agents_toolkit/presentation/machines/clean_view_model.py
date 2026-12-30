"""Cleaning a server (decision 21; the Windows client's Components/Machines/ViewModels/CleanMachineViewModel.cs): what
goes, the three kinds of data with check boxes ticked by default and what unticking keeps, the button that names the
server, then the run's steps and how it ended (the packages kept because something else needs them). A stored server is
cleaned through its helper with the key; Add machine cleans a server part that is there already through its setup
session, then goes on with the setup.

What a view watches: t, title, intro, button_text, sign_ins, transcripts, projects, removes_account, keeps_some,
is_choosing, result_text, has_result, kept_text, has_kept; `run` is a RunViewModel (its own properties). Read when
needed: succeeded. Its controls: toggle_sign_ins(), toggle_transcripts(), toggle_projects(), clean() (the danger
button), cancel_run(). Event: `cleaned` (Signal: the clean ended well; the shell closes the window, Add machine goes
on). The shell calls detach() when the screen closes (the run itself goes on) and show_texts(texts).
"""

from __future__ import annotations

import logging
import uuid

from agents_toolkit.events import Signal
from agents_toolkit.presentation.machines import run_steps
from agents_toolkit.presentation.machines.actions import MachinesActions
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import CleanData, MachineRunOutcome, SetupFailure, SetupFailureReason
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


def failed_outcome(error: BackendError) -> MachineRunOutcome:
    """A run's call the backend refused or lost, as a failed outcome (MachineRunOutcome.Failed)."""
    return MachineRunOutcome(
        failure=SetupFailure(reason=SetupFailureReason.FAILED, detail=error.message), kept_packages=()
    )


class CleanMachineViewModel(NotifyingModel):
    _sign_ins: bool = True
    _transcripts: bool = True
    _projects: bool = True
    _result_text: str = ""
    _kept_text: str = ""

    def __init__(
        self, actions: MachinesActions, texts: Texts, name: str, machine_id: str | None, session: str | None
    ) -> None:
        """machine_id: a stored server, cleaned through its helper with the key. session: a setup session (Add
        machine), cleaned through its login."""
        super().__init__()
        self._actions = actions
        self._texts = texts
        self._name = name
        self._machine_id = machine_id
        self._session = session
        self._succeeded = False
        self.run = RunViewModel(texts)
        self.cleaned = Signal()
        self._unsubscribe = actions.progress.connect(self.run.apply)

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def title(self) -> str:
        return self._texts.format_with(self._texts.clean_title, self._name)

    @property
    def intro(self) -> str:
        return self._texts.format_with(self._texts.clean_intro, self._name)

    @property
    def button_text(self) -> str:
        return self._texts.format_with(self._texts.clean_button, self._name)

    @property
    def sign_ins(self) -> bool:
        return self._sign_ins

    @property
    def transcripts(self) -> bool:
        return self._transcripts

    @property
    def projects(self) -> bool:
        return self._projects

    @property
    def removes_account(self) -> bool:
        """All three ticked: the agents' account goes too."""
        return self._sign_ins and self._transcripts and self._projects

    @property
    def keeps_some(self) -> bool:
        return not self.removes_account

    @property
    def is_choosing(self) -> bool:
        """The choices show until the clean starts."""
        return not self.run.has_started

    @property
    def result_text(self) -> str:
        """ "build box is clean…"; empty until it ended well."""
        return self._result_text

    @property
    def has_result(self) -> bool:
        return len(self._result_text) > 0

    @property
    def kept_text(self) -> str:
        return self._kept_text

    @property
    def has_kept(self) -> bool:
        return len(self._kept_text) > 0

    @property
    def succeeded(self) -> bool:
        return self._succeeded

    def toggle_sign_ins(self) -> None:
        self._choose("sign_ins", not self._sign_ins)

    def toggle_transcripts(self) -> None:
        self._choose("transcripts", not self._transcripts)

    def toggle_projects(self) -> None:
        self._choose("projects", not self._projects)

    def clean(self) -> None:
        start(self._clean(), _log, "machines: clean")

    def cancel_run(self) -> None:
        start(self._cancel(), _log, "machines: cancel the clean")

    def detach(self) -> None:
        """The screen closed: its run's reports are not followed any more (the run itself goes on)."""
        self._unsubscribe()

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        self.run.show_texts(texts)
        self.changed("t", "title", "intro", "button_text")

    async def _clean(self) -> None:
        if self.run.is_running:
            return
        self.run.start("clean-" + uuid.uuid4().hex, run_steps.clean())
        self.changed("is_choosing")
        self._show_result("", "")
        data = CleanData(sign_ins=self._sign_ins, transcripts=self._transcripts, projects=self._projects)
        run = self.run.id or ""
        try:
            outcome = await self._actions.clean_machine(run, self._machine_id, self._session, data)
        except BackendError as error:
            outcome = failed_outcome(error)
        self.run.end(outcome.failure)
        self._succeeded = outcome.succeeded
        if not outcome.succeeded:
            return
        texts = self._texts
        result = texts.format_with(texts.clean_done, self._name) if self._session is None else texts.clean_done_continue
        kept = (
            texts.format_with(texts.clean_kept_packages, ", ".join(outcome.kept_packages))
            if outcome.kept_packages
            else ""
        )
        self._show_result(result, kept)
        self.cleaned.emit()

    async def _cancel(self) -> None:
        run = self.run.id
        if not self.run.can_cancel or run is None:
            return
        self.run.cancelling()
        if not await self._actions.cancel_run(run):
            self.run.cancel_refused()

    def _show_result(self, result: str, kept: str) -> None:
        if self._set("result_text", result):
            self.changed("has_result")
        if self._set("kept_text", kept):
            self.changed("has_kept")

    def _choose(self, name: str, value: bool) -> None:
        if self._set(name, value):
            self.changed("removes_account", "keeps_some")
