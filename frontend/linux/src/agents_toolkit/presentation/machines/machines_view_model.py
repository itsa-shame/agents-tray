"""Settings › Machines (docs/remote-agents/ui.md; the Windows client's
Components/Machines/ViewModels/MachinesViewModel.cs), like an IDE's table settings: the machines table (this computer
first, each server with its address and state; "+ − ✎" add, remove and rename a server), then the selected server's
details — its connection with the problem worded and when it is tried again, address, key and build, Update… (a
sheet with the run's steps, UpdateSheet) and Clean…, links to its subscriptions and agents' CLIs on their pages — and
its folders (machines_folders.py). Machines and folders come from the backend's notifications through the shell.

What a view watches: t, rows (MachineRow: id, row_id, name, address, state, level, is_selected, is_editing, is_shown;
the renamed row's `editor`, a RenameEditor), selected (Machine), is_server_selected, is_local_selected, can_remove,
can_rename, connection_text, problem_text, has_problem, address_text, key_text, build_text, update_help,
has_update_help, can_update, can_open_update, can_clean, can_map_folder, subscriptions_link, installs_link,
update_done_text, has_update_done, shows_update; `update_run` is a RunViewModel. Folders: folder_rows (FolderRow:
row_id, local_folder, server_folder, state, level, is_selected), has_no_folders; `folder_details` is a
FolderDetailsViewModel.

Its controls: add() (+), remove() (−), rename() (✎), start_rename(id) (a double click on a row), select(id) (a row),
open_update() (Update…; its sheet runs update()), clean() (Clean…), show_subscriptions(), show_installs() (the
links), add_folder() (the folders' +), select_folder(local_folder), open_patterns() (Own patterns…, a sheet), and the
folders' − is folder_details.unmap(). `open_sheet` (set by the settings) shows a sheet over the window. The settings
call show_machines(machines), show_folders(folders), show_folder(machine_id, local_folder), show_texts(texts) and
cancel_editing() (Esc).
"""

from __future__ import annotations

import logging
import uuid
from collections.abc import Callable, Sequence

from agents_toolkit.domain import machines as machine_rules
from agents_toolkit.presentation.folders.actions import FoldersActions
from agents_toolkit.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_toolkit.presentation.folders.patterns_sheet import PatternsSheet
from agents_toolkit.presentation.machines import machine_states, run_steps
from agents_toolkit.presentation.machines.actions import MachinesActions
from agents_toolkit.presentation.machines.clean_view_model import failed_outcome
from agents_toolkit.presentation.machines.machines_folders import FoldersPart
from agents_toolkit.presentation.machines.models import MachineRow
from agents_toolkit.presentation.machines.run_view_model import RunViewModel
from agents_toolkit.presentation.machines.update_sheet import UpdateSheet
from agents_toolkit.presentation.settings.editors import RenameEditor
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import LOCAL_MACHINE_ID, Machine, MachineConnectionState
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_DETAILS = (
    "selected",
    "is_server_selected",
    "is_local_selected",
    "connection_text",
    "problem_text",
    "has_problem",
    "address_text",
    "key_text",
    "build_text",
    "memory_text",
    "update_help",
    "has_update_help",
    "subscriptions_link",
    "installs_link",
    "shows_update",
    "has_update_done",
)
_ACTIONS = ("can_remove", "can_rename", "can_update", "can_open_update", "can_clean", "can_map_folder")


class MachinesViewModel(FoldersPart):
    _rows: tuple[MachineRow, ...] = ()
    _update_done_text: str = ""

    def __init__(
        self,
        actions: MachinesActions,
        folders: FoldersActions,
        texts: Texts,
        show_page: Callable[[SettingsPageId, str | None], None],
    ) -> None:
        """show_page: opens another settings page with a machine chosen on it (Subscriptions, Installations)."""
        super().__init__()
        self._actions = actions
        self._folders = folders
        self._texts = texts
        self._show_page = show_page
        self._machines: tuple[Machine, ...] = ()
        self._selected_id: str | None = None
        self._renaming: str | None = None
        self._update_machine_id: str | None = None
        self.update_run = RunViewModel(texts)
        self.folder_details = FolderDetailsViewModel(folders, texts)
        self._rename_editor = RenameEditor(self._save, self._cancel_rename)
        actions.progress.connect(self.update_run.apply)
        self.update_run.watch_all(lambda _: self.changed(*_ACTIONS, "shows_update", "has_update_done"))
        self.open_sheet: Callable[[SheetViewModel], None] | None = None
        """Shows a sheet over the settings window (set by the settings)."""

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def rows(self) -> tuple[MachineRow, ...]:
        return self._rows

    @property
    def selected(self) -> Machine:
        """The machine the details show: the chosen one while it is listed, else this computer."""
        chosen = next((m for m in self._machines if m.id == self._selected_id), None)
        if chosen is not None:
            return chosen
        return self._machines[0] if self._machines else Machine(id=LOCAL_MACHINE_ID, name="")

    @property
    def is_local_selected(self) -> bool:
        return self.selected.is_local

    @property
    def can_remove(self) -> bool:
        return self.is_server_selected and not self.update_run.is_running

    @property
    def can_rename(self) -> bool:
        return self.is_server_selected and self._renaming is None

    @property
    def connection_text(self) -> str:
        return machine_states.state_text(self.selected, self._texts)

    @property
    def problem_text(self) -> str | None:
        return machine_states.problem_text(self.selected, self._texts)

    @property
    def has_problem(self) -> bool:
        return self.problem_text is not None

    @property
    def address_text(self) -> str:
        return machine_states.address(self.selected.endpoint)

    @property
    def key_text(self) -> str:
        endpoint = self.selected.endpoint
        identity = endpoint.identity_file if endpoint is not None else None
        return identity if identity is not None else self._texts.machine_key_agent

    @property
    def build_text(self) -> str:
        selected = self.selected
        if selected.known_build is not None:
            return selected.known_build
        build = selected.connection.build if selected.connection is not None else None
        return build if build is not None else self._texts.machine_build_unknown

    @property
    def memory_text(self) -> str:
        """The server's part of the shared memory, in a line."""
        return machine_states.memory_text(self.selected, self._texts)

    @property
    def update_help(self) -> str:
        """The server part is of another build: what Update does about it; empty otherwise."""
        selected = self.selected
        if not machine_states.needs_update(selected):
            return ""
        connection_build = selected.connection.build if selected.connection is not None else None
        theirs = connection_build or selected.known_build or "?"
        return self._texts.format_with(self._texts.update_help, theirs, self._actions.this_build)

    @property
    def has_update_help(self) -> bool:
        return len(self.update_help) > 0

    @property
    def can_update(self) -> bool:
        """Update reaches the server with the key: connected, or connected enough to see another build."""
        connection = self.selected.connection
        state = connection.state if connection is not None else None
        reachable = state in (MachineConnectionState.CONNECTED, MachineConnectionState.NEEDS_UPDATE)
        return self.is_server_selected and not self.update_run.is_running and reachable

    @property
    def can_clean(self) -> bool:
        return self.is_server_selected and not self.update_run.is_running

    @property
    def can_map_folder(self) -> bool:
        """A folder can be copied to the selected server now: it is connected."""
        connection = self.selected.connection
        return self.is_server_selected and connection is not None and connection.is_connected

    @property
    def subscriptions_link(self) -> str:
        return self._texts.format_with(self._texts.machine_subscriptions_link, self.selected.name)

    @property
    def installs_link(self) -> str:
        return self._texts.format_with(self._texts.machine_installs_link, self.selected.name)

    @property
    def update_done_text(self) -> str:
        return self._update_done_text

    @property
    def has_update_done(self) -> bool:
        return len(self._update_done_text) > 0 and self.shows_update

    @property
    def shows_update(self) -> bool:
        """The selected server's update ran in this opening: its steps show under the details."""
        return self.update_run.has_started and self._update_machine_id == self.selected.id

    def show_machines(self, machines: Sequence[Machine]) -> None:
        """The machines as `machines.list` / `machines.changed` gave them, this computer first."""
        self._machines = tuple(machines)
        if self._renaming is not None and all(m.id != self._renaming for m in self._machines):
            self._renaming = None
        self._show()

    def select(self, machine_id: str) -> None:
        """The page shows `machine_id` (a tile's or a session's machine, a new server, a row's click)."""
        if self._selected_id == machine_id:
            return
        self._selected_id = machine_id
        self._selected_folder = None
        self._cancel_rename()
        self._set_update_done("")
        self._show()

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        self.update_run.show_texts(texts)
        self.changed("t")
        self._show()

    def cancel_editing(self) -> bool:
        """Esc: a rename in progress stops. True when there was one."""
        editing = self._renaming is not None
        self._cancel_rename()
        return editing

    def add(self) -> None:
        self._actions.open_add_machine()

    def remove(self) -> None:
        if self.can_remove:
            start(self._actions.remove_machine(self.selected), _log, "machines: remove")

    def rename(self) -> None:
        self.start_rename(self.selected.id)

    def start_rename(self, machine_id: str) -> None:
        machine = next((m for m in self._machines if m.id == machine_id), None)
        if machine is None or machine.is_local:
            return
        self._selected_id = machine_id
        self._renaming = machine_id
        self._rename_editor.name = machine.name
        self._rename_editor.error = None
        self._show()

    @property
    def can_open_update(self) -> bool:
        """Update…: the update can run, or the selected server's update ran in this opening (the sheet shows it)."""
        return self.can_update or (self.is_server_selected and self.shows_update)

    def open_update(self) -> None:
        """Update…: the update's sheet for the selected server."""
        if self.can_open_update and self.open_sheet is not None:
            self.open_sheet(UpdateSheet(self, self._texts))

    def open_patterns(self) -> None:
        """Own patterns…: the selected folder's patterns in their sheet."""
        folder = self.folder_details.folder
        if folder is not None and self.open_sheet is not None:
            self.open_sheet(PatternsSheet(self.folder_details, self._texts, folder.local_folder))

    def update(self) -> None:
        """Update in its sheet: this tray's build on the server with the key; its steps in the sheet."""
        start(self._update(), _log, "machines: update")

    def clean(self) -> None:
        if self.can_clean:
            self._actions.open_clean(self.selected)

    def show_subscriptions(self) -> None:
        self._show_page(SettingsPageId.SUBSCRIPTIONS, self.selected.id)

    def show_installs(self) -> None:
        self._show_page(SettingsPageId.VERSIONS, self.selected.id)

    def _save(self) -> None:
        """The rename editor's Save (Enter or ✓)."""
        start(self._save_rename(), _log, "machines: rename")

    def _show(self) -> None:
        selected_id = self.selected.id
        texts = self._texts
        rows = tuple(
            MachineRow(
                machine.id,
                f"{texts.this_computer} ({machine.name})" if machine.is_local else machine.name,
                "" if machine.is_local else machine_states.address(machine.endpoint),
                machine_states.state_text(machine, texts),
                _level_of(machine),
                machine.id == selected_id,
                machine.id == self._renaming,
                self._rename_editor if machine.id == self._renaming else None,
            )
            for machine in self._machines
        )
        self._set("rows", rows)
        self._show_folder_rows()
        self.changed(*_DETAILS, *_ACTIONS)

    def _set_update_done(self, text: str) -> None:
        if self._set("update_done_text", text):
            self.changed("has_update_done")

    async def _save_rename(self) -> None:
        machine_id = self._renaming
        if machine_id is None:
            return
        editor = self._rename_editor
        if machine_rules.checked_name(editor.name) is None:
            editor.error = self._texts.machine_name_invalid
            return
        error = await self._actions.rename_machine(machine_id, editor.name)
        # Left (Esc, another row) while the backend saved it.
        if self._renaming != machine_id:
            return
        editor.error = error
        if error is None:
            self._cancel_rename()

    def _cancel_rename(self) -> None:
        if self._renaming is None:
            return
        self._renaming = None
        self._rename_editor.error = None
        self._show()

    async def _update(self) -> None:
        if not self.can_update:
            return
        machine = self.selected
        self._update_machine_id = machine.id
        self._set_update_done("")
        run = "update-" + uuid.uuid4().hex
        self.update_run.start(run, run_steps.update())
        try:
            outcome = await self._actions.update_machine(run, machine.id)
        except BackendError as error:
            outcome = failed_outcome(error)
        self.update_run.end(outcome.failure)
        if outcome.succeeded:
            name = outcome.machine.name if outcome.machine is not None else machine.name
            self._set_update_done(self._texts.format_with(self._texts.update_done, name))
        self._show()


def _level_of(machine: Machine) -> StateLevel:
    if machine.is_local:
        return StateLevel.NORMAL
    match machine.connection.state if machine.connection is not None else None:
        case MachineConnectionState.CONNECTED:
            return StateLevel.NORMAL
        case MachineConnectionState.CONNECTING:
            return StateLevel.BUSY
        case MachineConnectionState.UNREACHABLE:
            return StateLevel.CRITICAL
        case _:
            return StateLevel.CAUTION
