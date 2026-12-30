"""A folder's own patterns in a sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Folders/ViewModels/PatternsSheetViewModel.cs): the patterns one a line with how they read, git's rules
beside them for a repository, Save patterns and its refusal. The patterns are the folder details' own; Cancel drops
what was typed, and a saved change closes the sheet."""

from __future__ import annotations

import logging

from agents_toolkit.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts

_log = logging.getLogger(__name__)


class PatternsSheet(SheetViewModel):
    def __init__(self, details: FolderDetailsViewModel, texts: Texts, folder: str) -> None:
        """`folder`: the folder on this computer whose copy the patterns shape."""
        super().__init__(texts)
        self._details = details
        self._folder = folder
        self._saving = False
        self._saved = False
        self._unwatch = details.watch_all(lambda _: self.raise_frame())

    @property
    def details(self) -> FolderDetailsViewModel:
        return self._details

    @property
    def id(self) -> str:
        return "patterns"

    @property
    def title(self) -> str:
        return self.t.format_with(self.t.patterns_sheet_title, self._folder)

    @property
    def primary_text(self) -> str | None:
        return self.t.save_ignores

    @property
    def primary_id(self) -> str:
        return "folder-save-patterns"

    @property
    def can_primary(self) -> bool:
        return not self._saving and self._details.ignores_changed

    def _primary(self) -> None:
        start(self.save(), _log, "folders: save the patterns")

    def _on_closing(self) -> None:
        self._unwatch()
        if not self._saved:
            self._details.reset_ignores()

    async def save(self) -> None:
        self._saving = True
        self.raise_frame()
        try:
            self._saved = await self._details.save_ignores_async()
        finally:
            self._saving = False
            self.raise_frame()
        if self._saved:
            self.close()
