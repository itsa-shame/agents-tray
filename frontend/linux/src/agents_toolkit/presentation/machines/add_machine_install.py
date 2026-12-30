"""The Add machine window's install step (the Windows client's AddMachineViewModel.Install.cs): the setup through the
probe's session, its steps and output as they come, Cancel while it runs, then how it ended. A failed setup ends its
session (decision 10: the password is gone), so Retry probes again — from the server step when the password has to be
typed again — and the setup is run anew (it is idempotent)."""

from __future__ import annotations

import logging
import uuid

from agents_toolkit.domain import machines as machine_rules
from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.machines import run_steps
from agents_toolkit.presentation.machines.add_machine_base import AddMachineBase
from agents_toolkit.presentation.machines.clean_view_model import failed_outcome
from agents_toolkit.presentation.machines.models import AddMachineStep
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import Machine, SetupRequest
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class InstallPart(AddMachineBase):
    # Built by AddMachineViewModel.__init__.
    close_requested: Signal
    machine_added: Event[Machine]

    @property
    def succeeded(self) -> bool:
        return self._succeeded

    @property
    def done_text(self) -> str:
        return self._done_text

    @property
    def can_retry(self) -> bool:
        return not self.run.is_running and self.run.has_failure and not self._succeeded

    @property
    def can_continue(self) -> bool:
        """Inside another flow, once the server is set up: Next goes on there with it."""
        return self.is_embedded and self._succeeded and self._added is not None

    def go_on(self) -> None:
        """Next after the setup inside another flow."""
        if self.can_continue and self._added is not None and self._embedding is not None:
            self._embedding.go_on(self._added)

    def set_up(self) -> None:
        """Set up / Update in place / Set up again: the setup through the probe's session."""
        start(self._set_up_machine(), _log, "add machine: set up")

    def cancel_run(self) -> None:
        start(self._cancel_run(), _log, "add machine: cancel the setup")

    def retry(self) -> None:
        """Retry: a new probe (the password typed again where the login needs it), then Set up again."""
        start(self._retry(), _log, "add machine: retry")

    def close(self) -> None:
        """Close after the run, Cancel before it: the shell closes the window."""
        self.close_requested.emit()

    async def _set_up_machine(self) -> None:
        session, key, name = self._session, self._selected_key, machine_rules.checked_name(self._name)
        if not self.can_set_up or session is None or key is None or name is None:
            return
        chosen = self._chosen_agents
        run = "add-" + uuid.uuid4().hex
        self._set_step(AddMachineStep.INSTALL)
        self.run.start(run, run_steps.set_up(chosen))
        self.changed("can_retry")
        try:
            request = SetupRequest(
                name=name, public_key=key, agents=chosen, agents_sudo=True if self._agents_sudo else None
            )
            outcome = await self._actions.set_up(run, session, request)
        except BackendError as error:
            outcome = failed_outcome(error)
        finally:
            # A setup ends its session whatever the result.
            self._session = None
        self.run.end(outcome.failure)
        self._added = outcome.machine if outcome.succeeded else None
        if self._set("succeeded", outcome.succeeded):
            self.changed("can_retry")
        added = outcome.machine.name if outcome.machine is not None else name
        self._set("done_text", self._texts.format_with(self._texts.set_up_done, added) if outcome.succeeded else "")
        self.changed("can_retry", "can_continue")
        if outcome.machine is not None:
            self.machine_added.emit(outcome.machine)

    async def _cancel_run(self) -> None:
        run = self.run.id
        if not self.run.can_cancel or run is None:
            return
        self.run.cancelling()
        if not await self._actions.cancel_run(run):
            self.run.cancel_refused()

    async def _retry(self) -> None:
        if not self.can_retry:
            return
        self.run.reset()
        self.changed("can_retry")
        if self.is_password_auth or self._password_used:
            self._set("password_again", True)
            self._set_step(AddMachineStep.SERVER)
            self._set_error(self._texts.retry_needs_password, "")
            return
        server = self._checked_server()
        if server is not None:
            await self._probe(server, "")
