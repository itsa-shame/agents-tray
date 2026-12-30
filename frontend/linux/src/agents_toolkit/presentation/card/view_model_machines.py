"""The card's servers (docs/remote-agents/ui.md, The card; the Windows client's
Components/Card/ViewModels/CardViewModel.Machines.cs): a server's tile names its machine and, while the machine cannot
be reached, is drawn faint with "New agent" waiting and saying why; a server's session row names its machine, attaches
a terminal to a detached session (busy until a terminal shows it), opens the local folder its copy is of, and opens a
folder's conflicts in the settings; a launch on a server shows its folder's first copy on the tile and the launch line
until the call returns.

The controller sets `machines` (machines.list, machines.changed) and `folder_mappings` (folders.list, folders.changed)
and tells launch_waiting(placeholder, request) when the actions start a server's launch. Raised: `can_start_agent`,
`launch_note`, `has_launch_note`. Events: `folder_requested` (a row's Resolve: the mapping), `machine_requested` (a
tile's machine mark: the machine's id).
"""

from __future__ import annotations

import dataclasses
import logging
from collections.abc import Mapping, Sequence
from datetime import UTC, datetime, timedelta
from types import MappingProxyType

from agents_toolkit.domain import sessions
from agents_toolkit.presentation.card.items import SessionItem
from agents_toolkit.presentation.card.models import AccountRow, SessionRow
from agents_toolkit.presentation.card.recent_places import RecentPlaces
from agents_toolkit.presentation.card.view_model_tiles import TilesMixin
from agents_toolkit.presentation.folders import folder_states
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.models import (
    FolderActivity,
    FolderState,
    LaunchRequest,
    Machine,
    SessionsSnapshot,
    is_local_machine,
    subscription_key,
)

_log = logging.getLogger(__name__)

ATTACH_WAIT = timedelta(seconds=45)
"""How long a session waits for its attached terminal before the row stops looking busy."""

_NO_ATTACHES: Mapping[str, datetime] = MappingProxyType({})


def attach_key(machine_id: str | None, pid: int) -> str:
    return f"{machine_id}:{pid}"


class MachinesMixin(TilesMixin):
    _attaching: Mapping[str, datetime] = _NO_ATTACHES
    _can_start_agent: bool = True
    _launch_note: str = ""
    _is_launch_copying: bool = False
    _launch_copy_fraction: float = 0.0
    _is_launch_copy_unmeasured: bool = False
    _launch_wait: tuple[str, LaunchRequest] | None = None
    _machines: tuple[Machine, ...] = ()

    @property
    def machines(self) -> tuple[Machine, ...]:
        """The machines as the backend last told them (the tiles' and rows' marks; set by the controller, shown by the
        next apply())."""
        return self._machines

    @machines.setter
    def machines(self, value: Sequence[Machine]) -> None:
        self._machines = tuple(value)
        self._search.apply_places(RecentPlaces(self._folder_mappings, self._machines))

    @property
    def folder_mappings(self) -> tuple[FolderState, ...]:
        """The folder mappings as the backend last told them: a server's session row marks its folder's state, a
        launch's tile its first copy, the settings list them (set by the controller)."""
        return self._folder_mappings

    @folder_mappings.setter
    def folder_mappings(self, value: Sequence[FolderState]) -> None:
        self._folder_mappings = tuple(value)
        self._settings.show_folders(self._folder_mappings)
        self._search.apply_places(RecentPlaces(self._folder_mappings, self._machines))
        if self._launch_wait is not None:
            self._show_accounts([item.row for item in self._accounts])

    @property
    def can_start_agent(self) -> bool:
        """ "New agent" can start the selected tile's agent: its machine can be reached."""
        return self._can_start_agent

    @property
    def launch_note(self) -> str:
        """Under the launch line while a launch on a server waits for its folder's first copy ("Copying to build box:
        files: 120 of 300"); else why the selected server cannot be reached; "" otherwise."""
        return self._launch_note

    @property
    def has_launch_note(self) -> bool:
        return bool(self._launch_note)

    @property
    def is_launch_copying(self) -> bool:
        """A server's launch waits for its folder's first copy: the bar under the note shows it."""
        return self._is_launch_copying

    @property
    def launch_copy_fraction(self) -> float:
        """The first copy's progress, 0 to 1 (0 while it cannot be measured)."""
        return self._launch_copy_fraction

    @property
    def is_launch_copy_unmeasured(self) -> bool:
        """The copy has not counted its bytes yet (or is being prepared): the bar pulses."""
        return self._is_launch_copy_unmeasured

    def launch_waiting(self, placeholder: str, request: LaunchRequest) -> None:
        """A launch on a server is on its way (the controller tells it): its folder's first copy shows on the tile."""
        self._launch_wait = (placeholder, request)
        self._show_accounts([item.row for item in self._accounts])

    def show_machine(self, machine_id: str) -> None:
        """Settings › Machines on a tile's machine (its mark's click)."""
        self.machine_requested.emit(machine_id)

    def _machine_name_of(self, machine_id: str | None) -> str:
        if machine_id is None or is_local_machine(machine_id):
            return ""
        return next((machine.name for machine in self._machines if machine.id == machine_id), machine_id)

    def _machine_of(self, machine_id: str | None) -> Machine | None:
        return next((machine for machine in self._machines if machine.id == machine_id), None)

    def _focus(self, row: SessionRow) -> None:
        """A click on a detached row attaches a terminal: the row looks busy until one shows the session. A headless
        run has no window to go to."""
        if row.headless:
            return
        if row.is_server and row.detached:
            if row.attaching:
                return
            key = attach_key(row.machine_id, row.pid)
            self._attaching = MappingProxyType({**self._attaching, key: datetime.now(UTC)})
            self._set("sessions", tuple(_with_attaching(item, row) for item in self._sessions))
        spawn(self._actions.focus(row), _log, "focusing a session")

    def _fresh_attaches(self, snapshot: SessionsSnapshot) -> Mapping[str, datetime]:
        """The attaches still waited on: of sessions still detached, not older than ATTACH_WAIT."""
        detached = {
            attach_key(active.machine_id, active.pid) for active in snapshot.sessions if sessions.is_detached(active)
        }
        now = datetime.now(UTC)
        return MappingProxyType(
            {key: at for key, at in self._attaching.items() if key in detached and now - at <= ATTACH_WAIT}
        )

    def _request_folder(self, row: SessionRow) -> None:
        """A row's Resolve: the settings open on that folder."""
        if row.machine_id is None or row.local_folder is None:
            return
        mapping = next(
            (
                folder
                for folder in self._folder_mappings
                if folder.machine_id == row.machine_id and folder.local_folder == row.local_folder
            ),
            None,
        )
        if mapping is not None:
            self.folder_requested.emit(mapping)

    def _waited_folder(self) -> FolderState | None:
        """The launch waited on, while its call has not returned and its folder's first copy goes on."""
        if self._launch_wait is None:
            return None
        request = self._launch_wait[1]
        if request.machine_id is None:
            return None
        return next(
            (
                folder
                for folder in self._folder_mappings
                if folder.machine_id == request.machine_id and _same_folder(folder.local_folder, request.folder)
            ),
            None,
        )

    def _tile_progress(self, row: AccountRow) -> float | None:
        """The first copy's progress on the tile that launched it: 0 to 100, or None for none."""
        if self._launch_wait is None:
            return None
        request = self._launch_wait[1]
        if subscription_key(request.machine_id, request.account_id) != row.key:
            return None
        folder = self._waited_folder()
        if folder is None or not folder_states.is_before_first_pass_end(folder):
            return None
        percent = folder_states.percent(folder.progress)
        return percent if percent is not None else 0.0

    def _show_launch_note(self, selected: AccountRow | None) -> None:
        """The launch line's note: a first copy's progress, else why the selected server cannot be reached."""
        waited = self._waited_folder()
        t = self._t
        percent: float | None = None
        copying = waited is not None and folder_states.is_before_first_pass_end(waited)
        if waited is not None and copying:
            name = self._machine_name_of(waited.machine_id)
            if waited.activity == FolderActivity.FIRST_PASS:
                progress = folder_states.progress(waited.progress, t)
                note = t.format_with(t.launch_copying, name, progress if progress is not None else t.folder_copying)
                percent = folder_states.percent(waited.progress)
            else:
                note = t.format_with(t.launch_preparing, name)
        else:
            note = selected.unavailable_text if selected is not None and not selected.is_available else ""
        if self._set("launch_note", note):
            self.changed("has_launch_note")
        self._set("launch_copy_fraction", percent / 100 if percent is not None else 0.0)
        self._set("is_launch_copy_unmeasured", copying and percent is None)
        self._set("is_launch_copying", copying)

    def _after_selection(self, selected: AccountRow | None) -> None:
        """ "New agent" waits for a server that cannot be reached; the note under the launch line says why."""
        self._set("can_start_agent", selected is not None and selected.is_available)
        self._show_launch_note(selected)

    def _clear_launch_wait(self, launch_id: str) -> None:
        if self._launch_wait is None or self._launch_wait[0] != launch_id:
            return
        self._launch_wait = None
        self._show_accounts([item.row for item in self._accounts])

    def _forget_launch_wait(self) -> None:
        self._launch_wait = None


def _with_attaching(item: SessionItem, row: SessionRow) -> SessionItem:
    """The session item of `row` marked as attaching; any other unchanged."""
    current = item.row
    if current.pid != row.pid or current.machine_id != row.machine_id:
        return item
    return dataclasses.replace(item, row=dataclasses.replace(current, attaching=True))


def _same_folder(first: str, second: str) -> bool:
    """Two spellings of one local folder: trailing separators left out (Linux paths compare case-sensitively)."""
    return first.rstrip("\\/") == second.rstrip("\\/")
