"""The sync with the master as a sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/Sheets/SyncSheetViewModel.cs): Choose ticks the items once the backend's preview came,
Review lists what the ticked ones change (or that nothing would), Sync writes them and Done says what it did. The work
is SyncEditor's; closing the sheet ends the sync as Cancel did on the page."""

from __future__ import annotations

from enum import IntEnum

from agents_toolkit.presentation.settings.sync_editor import SyncEditor
from agents_toolkit.presentation.sheets.sheet_step import SheetStep, path
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts


class SyncStep(IntEnum):
    CHOOSE = 0
    REVIEW = 1
    DONE = 2


class SyncSheet(SheetViewModel):
    def __init__(self, sync: SyncEditor, texts: Texts) -> None:
        super().__init__(texts)
        self._sync = sync
        self._step = SyncStep.CHOOSE
        self._unwatch = sync.watch_all(lambda _: self.raise_frame())

    @property
    def sync(self) -> SyncEditor:
        return self._sync

    @property
    def step(self) -> SyncStep:
        return self._step

    @property
    def id(self) -> str:
        return "sync"

    @property
    def title(self) -> str:
        return self._sync.title

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        t = self.t
        return path(
            (("Choose", t.sheet_step_choose), ("Review", t.sheet_step_review), ("Done", t.sheet_step_done)), self._step
        )

    @property
    def can_go_back(self) -> bool:
        """Back from Review, and from Done after a refusal (the sync can be tried again)."""
        sync = self._sync
        return not sync.busy and (self._step == SyncStep.REVIEW or (self._step == SyncStep.DONE and not sync.has_done))

    @property
    def primary_text(self) -> str | None:
        if self._step == SyncStep.CHOOSE:
            return self.t.next
        return self.t.sync_apply if self._step == SyncStep.REVIEW else None

    @property
    def primary_id(self) -> str:
        return "sync-form-apply" if self._step == SyncStep.REVIEW else "sheet-next"

    @property
    def can_primary(self) -> bool:
        sync = self._sync
        if self._step == SyncStep.REVIEW:
            return sync.can_apply
        return not sync.busy and len(sync.chosen) > 0

    @property
    def close_text(self) -> str:
        return self._sync.close_text

    @property
    def busy_text(self) -> str | None:
        if not self._sync.busy:
            return None
        return self.t.sheet_working if self._step == SyncStep.DONE else self.t.sheet_reading

    def _primary(self) -> None:
        if self._step == SyncStep.CHOOSE:
            self._go_to(SyncStep.REVIEW)
            return
        self._go_to(SyncStep.DONE)
        self._sync.apply()

    def _back(self) -> None:
        self._go_to(SyncStep.REVIEW if self._step == SyncStep.DONE else SyncStep.CHOOSE)

    def _on_closing(self) -> None:
        self._unwatch()
        self._sync.cancel()

    def _go_to(self, step: SyncStep) -> None:
        self._step = step
        self.changed("step")
        self.raise_frame()
