"""The import of the agents' own memories as a sheet over the settings (docs/settings-sheets/PLAN.md; the Windows
client's Components/Memory/ViewModels/MemoryImportSheetViewModel.cs): Find reads the agents' folders as soon as the
sheet opens (nothing found ends there), Choose ticks the groups in a list that fills the sheet, Import writes them and
says what it did; Back from Import goes to Choose with the new counts. The work is MemoryImportViewModel's."""

from __future__ import annotations

import logging
from enum import IntEnum

from agents_toolkit.presentation.memory.import_view_model import MemoryImportViewModel
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_step import SheetStep, path
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts

_log = logging.getLogger(__name__)


class ImportStep(IntEnum):
    FIND = 0
    CHOOSE = 1
    IMPORT = 2


class MemoryImportSheet(SheetViewModel):
    def __init__(self, importer: MemoryImportViewModel, texts: Texts) -> None:
        super().__init__(texts)
        self._importer = importer
        self._step = ImportStep.FIND
        self._unwatch = importer.watch_all(lambda _: self.raise_frame())

    @property
    def importer(self) -> MemoryImportViewModel:
        return self._importer

    @property
    def step(self) -> ImportStep:
        return self._step

    @property
    def id(self) -> str:
        return "memory-import"

    @property
    def title(self) -> str:
        return self.t.memory_import_title

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        t = self.t
        return path(
            (
                ("Find", t.memory_import_step_find),
                ("Choose", t.memory_import_step_choose),
                ("Import", t.memory_import_step_import),
            ),
            self._step,
        )

    @property
    def can_go_back(self) -> bool:
        return self._step == ImportStep.IMPORT and self._importer.working is None

    @property
    def primary_text(self) -> str | None:
        return self.t.memory_import_run if self._step == ImportStep.CHOOSE else None

    @property
    def primary_id(self) -> str:
        return "memory-import-run"

    @property
    def can_primary(self) -> bool:
        return self._importer.can_import

    @property
    def close_text(self) -> str:
        """Close once something was imported or nothing was found; Cancel before."""
        finished = self._step == ImportStep.IMPORT and self._importer.working is None
        return self.t.close if finished or self._importer.show_none else self.t.cancel

    async def start_async(self) -> None:
        """The sheet opened: the filter is cleared and the folders are read; groups found go to Choose."""
        self._importer.set_filter("")
        await self._importer.find_async()
        if self._importer.has_rows and self._step == ImportStep.FIND:
            self._go_to(ImportStep.CHOOSE)

    def _primary(self) -> None:
        self._go_to(ImportStep.IMPORT)
        start(self._importer.import_async(), _log, "memory: importing the agents' notes")

    def _back(self) -> None:
        self._go_to(ImportStep.CHOOSE)

    def _on_closing(self) -> None:
        self._unwatch()

    def _go_to(self, step: ImportStep) -> None:
        self._step = step
        self.changed("step")
        self.raise_frame()
