"""The machines' screens' calls (docs/remote-agents/ui.md; the Windows client's Common/Shell/AgentActions.Machines.cs):
adding, updating, cleaning, renaming and removing a server over the backend's `machines.*`, the key file picker, and the
runs' progress handed on. The setup login's password passes through `probe` only and is never logged (SetupLogin's own
repr leaves it out).

The C# partial class is a base class here: MachineActions derives from VersionActions, FolderActions from it.
"""

from __future__ import annotations

import logging

from agents_toolkit.events import Event
from agents_toolkit.presentation.shell.agent_actions_versions import VersionActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.models import (
    AgentKind,
    CleanData,
    HostKeyOffer,
    Machine,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    PublicKeyFile,
    SetupLogin,
    SetupRequest,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode

_log = logging.getLogger(__name__)

UNKNOWN_BUILD = "?"
"""This tray's build while the backend has not said it (its welcome carried none)."""


class MachineActions(VersionActions):
    @property
    def this_build(self) -> str:
        """The backend's build (its welcome's): what an update puts on a server; "?" when it did not say."""
        build = self._state.build
        return build if build else UNKNOWN_BUILD

    @property
    def progress(self) -> Event[MachineProgress]:
        """A step of a run as it goes (the controller forwards `machines.progress` through report_progress)."""
        return self._machine_progress

    def report_progress(self, progress: MachineProgress) -> None:
        """The controller hands `machines.progress` on here, on the main loop."""
        self.progress.emit(progress)

    def open_add_machine(self) -> None:
        self.open_add_machine_window()

    def open_add_subscription(self, machine_id: str | None, agent: AgentKind) -> None:
        """The Subscriptions page's "+": the Add subscription window with the page's machine chosen."""
        self.open_add_subscription_window(agent, machine_id)

    def open_clean(self, machine: Machine) -> None:
        self.open_clean_window(machine)

    async def host_key(self, address: str, port: int) -> HostKeyOffer:
        return await self._backend.machines.host_key(address, port)

    async def trust_host_key(self, address: str, port: int, fingerprint: str) -> HostKeyOffer:
        return await self._backend.machines.trust_host_key(address, port, fingerprint)

    async def public_keys(self) -> tuple[PublicKeyFile, ...]:
        return await self._backend.machines.public_keys()

    async def create_key(self) -> PublicKeyFile:
        return await self._backend.machines.create_key()

    async def probe(self, login: SetupLogin) -> MachineProbe:
        _log.info("machines: probe %r", login)
        return await self._backend.machines.probe(login)

    async def set_up(self, run: str, session: str, request: SetupRequest) -> MachineRunOutcome:
        _log.info("machines: set up %s (%s)", request.name, run)
        return await self._backend.machines.set_up(run, session, request)

    async def update_machine(self, run: str, machine_id: str) -> MachineRunOutcome:
        _log.info("machines: update %s (%s)", machine_id, run)
        return await self._backend.machines.update(run, machine_id)

    async def clean_machine(
        self, run: str, machine_id: str | None, session: str | None, data: CleanData
    ) -> MachineRunOutcome:
        _log.info("machines: clean %s (%s, %s)", machine_id or "through a setup session", run, data)
        return await self._backend.machines.clean(run, machine_id, session, data)

    async def cancel_run(self, run: str) -> bool:
        try:
            return await self._backend.machines.cancel(run)
        except BackendError:
            _log.exception("machines: could not cancel the run %s", run)
            return False

    def end_session(self, session: str) -> None:
        spawn(self._end_session(session), _log, "machines: end a setup session")

    async def rename_machine(self, machine_id: str, name: str) -> str | None:
        try:
            await self._backend.machines.rename(machine_id, name)
            return None
        except BackendError as error:
            _log.exception("machines: could not rename %s", machine_id)
            texts = self._texts
            if error.code == BackendErrorCode.INVALID_ARGUMENT:
                return texts.machine_name_invalid
            return f"{texts.action_error}: {error.message}"

    async def remove_machine(self, machine: Machine) -> None:
        texts = self._texts
        if not await self._confirm(
            texts.format_with(texts.remove_machine_title, machine.name),
            texts.remove_machine_text,
            texts.remove_machine_confirm,
        ):
            return
        try:
            await self._backend.machines.remove(machine.id)
        except BackendError as error:
            _log.exception("machines: could not remove %s", machine.id)
            await self.info(texts.action_error, error.message)

    async def pick_key_file(self) -> str | None:
        with self._host.hold_open():
            owner = self._host.picker_owner
            return await self._platform.pick_file(owner) if owner is not None else None

    async def _end_session(self, session: str) -> None:
        try:
            await self._backend.machines.end_session(session)
        except BackendError as error:
            # The session ends by itself after 30 minutes; the password goes with it then.
            _log.warning("machines: the setup session could not be ended now: %s", error.message)
