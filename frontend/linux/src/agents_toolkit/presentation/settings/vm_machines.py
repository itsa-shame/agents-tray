"""The settings' machines (docs/remote-agents/ui.md; the Windows client's
Components/Settings/ViewModels/SettingsViewModel.Machines.cs): the Machines page (`machines`, a MachinesViewModel), and
the machine select the Subscriptions and Installations pages show once a server is stored ("This computer (host)", then
each server by its name). A server's subscriptions and installs live there (decision 4): those pages ask the backend
about the machine shown; while it is not connected they say why.
"""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.presentation.machines import machine_states
from agents_toolkit.presentation.machines.machines_view_model import MachinesViewModel
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.protocol.models import LOCAL_MACHINE_ID, FolderState, Machine


class MachinesPart(SettingsBase):
    _machines_model: MachinesViewModel
    _machine_options: tuple[SelectOption[str], ...]

    def _init_machines(self) -> None:
        self._machine_options = ()
        self._machines_model = MachinesViewModel(self._actions, self._actions, self._t, self.show_page)

    @property
    def machines(self) -> MachinesViewModel:
        """Settings › Machines."""
        return self._machines_model

    @property
    def has_servers(self) -> bool:
        """A server is stored: the Subscriptions and Installations pages show the machine select."""
        return len(self._servers) > 0

    @property
    def machine_options(self) -> tuple[SelectOption[str], ...]:
        """This computer, then each server: the machine select's options (the value is the machine's id, "local"
        first)."""
        return self._machine_options

    def show_machines(self, machines: Sequence[Machine]) -> None:
        """The machines as machines.list / machines.changed gave them, this computer first."""
        self._all_machines = tuple(machines)
        self._servers = tuple(machine for machine in machines if not machine.is_local)
        self._machines_model.show_machines(self._all_machines)
        self.changed("has_servers")
        self._update_subscriptions()
        if self._is_versions_page_shown():
            self._refresh_versions(False)
        self._update_versions()

    def show_folders(self, folders: Sequence[FolderState]) -> None:
        """The folder mappings as folders.list / folders.changed gave them."""
        self._machines_model.show_folders(tuple(folders))

    def show_page(self, page: SettingsPageId, machine_id: str | None = None) -> None:
        """The settings open on `page` ("Tile settings…" in the card's menus); with `machine_id` the Subscriptions or
        Installations page shows that machine, the Machines page selects it."""
        match page:
            case SettingsPageId.SUBSCRIPTIONS:
                self.choose_subscriptions_machine(machine_id if machine_id is not None else LOCAL_MACHINE_ID)
            case SettingsPageId.VERSIONS:
                self._choose_version_machine(machine_id if machine_id is not None else LOCAL_MACHINE_ID)
            case SettingsPageId.MACHINES if machine_id is not None:
                self._machines_model.select(machine_id)
            case _:
                pass
        self._select_page(page)

    def show_folder(self, machine_id: str, local_folder: str) -> None:
        """The Machines page on one of a server's folders (a session row's Resolve)."""
        self._machines_model.show_folder(machine_id, local_folder)
        self._select_page(SettingsPageId.MACHINES)

    def _is_versions_page_shown(self) -> bool:
        return self._selected_page == SettingsPageId.VERSIONS

    def _show_machine_options(self) -> None:
        t = self._t
        options = tuple(
            SelectOption(
                machine.id, t.format_with(t.this_computer_option, machine.name) if machine.is_local else machine.name
            )
            for machine in self._all_machines
        )
        self._set("machine_options", options)

    def _machine_note(self, machine_id: str | None) -> str:
        """A server that is not connected: "build box is not connected: unreachable" and why; "" otherwise."""
        server = next((server for server in self._servers if server.id == machine_id), None) if machine_id else None
        if server is None or machine_states.is_available(server):
            return ""
        note = machine_states.unavailable_text(server, self._t)
        problem = machine_states.problem_text(server, self._t)
        return f"{note}. {problem}" if problem is not None else note

    def _machines_cancel_editing(self) -> bool:
        return self._machines_model.cancel_editing()
