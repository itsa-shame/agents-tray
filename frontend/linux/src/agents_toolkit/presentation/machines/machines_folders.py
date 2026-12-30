"""The selected server's folders on Settings › Machines (the Windows client's MachinesViewModel.Folders.cs): a table of
its mappings (the folder here, its copy there, the state in a few words), "+" to copy another folder there (a folder
picker, then the review), and the selected mapping's details (FolderDetailsViewModel). A card's conflict mark opens the
page on its mapping (show_folder)."""

from __future__ import annotations

import logging
from collections.abc import Sequence
from datetime import UTC, datetime

from agents_toolkit.presentation.folders import folder_states
from agents_toolkit.presentation.folders.actions import FoldersActions
from agents_toolkit.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_toolkit.presentation.machines.models import FolderRow
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import FolderState, Machine

_log = logging.getLogger(__name__)


class FoldersPart(NotifyingModel):
    # Built by MachinesViewModel.__init__.
    _folders: FoldersActions
    _texts: Texts
    folder_details: FolderDetailsViewModel

    _folder_rows: tuple[FolderRow, ...] = ()
    _mappings: tuple[FolderState, ...] = ()
    _selected_folder: str | None = None

    @property
    def folder_rows(self) -> tuple[FolderRow, ...]:
        return self._folder_rows

    @property
    def has_no_folders(self) -> bool:
        return not self._folder_rows

    @property
    def selected(self) -> Machine:
        """The machine the details show (machines_view_model.py)."""
        raise NotImplementedError

    @property
    def is_server_selected(self) -> bool:
        return not self.selected.is_local

    def show_folders(self, folders: Sequence[FolderState]) -> None:
        """The mappings as `folders.list` / `folders.changed` gave them."""
        self._mappings = tuple(folders)
        self._show_folder_rows()

    def show_folder(self, machine_id: str, local_folder: str) -> None:
        """The page shows a server's mapping (a conflict mark on the card was clicked)."""
        self.select(machine_id)
        self._selected_folder = local_folder
        self._show_folder_rows()

    def select_folder(self, local_folder: str) -> None:
        self._selected_folder = local_folder
        self._show_folder_rows()

    def add_folder(self) -> None:
        """ "+" on the folders table: a folder picked, reviewed and copied to the selected server."""
        if self.is_server_selected:
            start(self._folders.map_folder(self.selected.id), _log, "folders: map a folder")

    def select(self, machine_id: str) -> None:
        """The page shows `machine_id` (machines_view_model.py)."""
        raise NotImplementedError

    def _show_folder_rows(self) -> None:
        machine = self.selected
        mine = [folder for folder in self._mappings if folder.machine_id == machine.id]
        chosen = next((folder for folder in mine if folder.local_folder == self._selected_folder), None)
        selected = chosen if chosen is not None else (mine[0] if mine else None)
        texts = self._texts
        rows = tuple(
            FolderRow(
                folder.local_folder,
                folder.server_folder,
                status.text,
                status.level,
                folder is selected,
            )
            for folder in mine
            for status in (folder_states.status(folder, texts),)
        )
        if self._set("folder_rows", rows):
            self.changed("has_no_folders")
        self.folder_details.show(selected, texts, datetime.now(UTC))
