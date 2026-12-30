"""The session history page (UI/Components/Settings/ViewModels/SettingsViewModel.History.cs).

A table of project folders (the pinned and hidden ones, the recent ones, every folder the history read, and folders
added here) with a check box to pin a folder's tab and one to show it. Drafted like the other pages; a history tab's
menu saves at once.
"""

from __future__ import annotations

import logging
from collections.abc import Sequence

from agents_toolkit.domain import history as history_rules
from agents_toolkit.domain.text import distinct_ignore_case, fold
from agents_toolkit.presentation.settings.rows import HistoryFolderRow
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import HistoryFolders

_log = logging.getLogger(__name__)


class HistoryPart(SettingsBase):
    _added_folders: tuple[str, ...]
    _history_rows: tuple[HistoryFolderRow, ...]
    _known_folders: tuple[str, ...]

    def _init_history(self) -> None:
        self._added_folders = ()
        self._history_rows = ()
        self._known_folders = ()

    @property
    def history_rows(self) -> tuple[HistoryFolderRow, ...]:
        return self._history_rows

    @property
    def has_history_rows(self) -> bool:
        return len(self._history_rows) > 0

    @property
    def has_no_history_rows(self) -> bool:
        return not self.has_history_rows

    @property
    def _shown_history(self) -> HistoryFolders:
        """The pinned and hidden folders the page shows: the drafted ones, else the saved ones."""
        if self._draft.history is not None:
            return self._draft.history
        return self._config.history if self._config is not None else history_rules.NONE

    def set_known_folders(self, folders: Sequence[str]) -> None:
        """The recent folders and those the history read: the table offers them besides the pinned and hidden ones."""
        same = len(folders) == len(self._known_folders) and all(
            fold(first) == fold(second) for first, second in zip(folders, self._known_folders, strict=True)
        )
        if same:
            return
        self._known_folders = tuple(folders)
        self._update_history()

    def add_history_folder(self) -> None:
        """ "Add folder…": a folder the history has not read yet, to pin or hide ahead."""
        start(self._add_history_folder_async(), _log, "adding a history folder")

    def toggle_folder_pin(self, folder: str) -> None:
        shown = self._shown_history
        pinned = history_rules.is_pinned(shown, folder)
        self._change_history(history_rules.unpin(shown, folder) if pinned else history_rules.pin(shown, folder))

    def toggle_folder_shown(self, folder: str) -> None:
        shown = self._shown_history
        hidden = history_rules.is_hidden(shown, folder)
        self._change_history(history_rules.show(shown, folder) if hidden else history_rules.hide(shown, folder))

    def _change_history(self, folders: HistoryFolders) -> None:
        self._change(self._with_draft(history=folders))

    async def _add_history_folder_async(self) -> None:
        folder = await self._actions.pick_folder()
        if folder is not None:
            self._added_folders = (*self._added_folders, history_rules.key(folder))
            self._update_history()

    def _update_history(self) -> None:
        shown = self._shown_history
        folders = distinct_ignore_case(
            [
                history_rules.key(folder)
                for folder in (
                    *history_rules.pinned_of(shown),
                    *history_rules.hidden_of(shown),
                    *self._added_folders,
                    *self._known_folders,
                )
            ]
        )
        self._set(
            "history_rows",
            tuple(
                HistoryFolderRow(
                    folder=folder,
                    is_pinned=history_rules.is_pinned(shown, folder),
                    is_shown=not history_rules.is_hidden(shown, folder),
                )
                for folder in folders
            ),
        )
        self.changed("has_history_rows", "has_no_history_rows")
